package com.example

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ExperimentalLayoutApi
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.WindowInsets
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.safeDrawing
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.CheckCircle
import androidx.compose.material.icons.filled.CloudQueue
import androidx.compose.material.icons.filled.Fingerprint
import androidx.compose.material.icons.filled.Security
import androidx.compose.material.icons.filled.WarningAmber
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.FilledTonalButton
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import com.example.ui.theme.MyApplicationTheme
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import okhttp3.MediaType.Companion.toMediaType
import okhttp3.OkHttpClient
import okhttp3.Request
import okhttp3.RequestBody.Companion.toRequestBody
import org.json.JSONObject
import java.util.UUID
import java.util.concurrent.TimeUnit

class MainActivity : ComponentActivity() {
  override fun onCreate(savedInstanceState: Bundle?) {
    super.onCreate(savedInstanceState)
    enableEdgeToEdge()
    setContent {
      MyApplicationTheme {
        LastEvidenceLauncherScreen()
      }
    }
  }
}

private data class BackendProbeUiState(
  val isLoading: Boolean = false,
  val isHealthy: Boolean = false,
  val statusHeadline: String = "Checking backend at 10.0.2.2:4000...",
  val catalogSummary: String = "No catalog fetched yet.",
  val queueResponseSummary: String = "Tap Join Match Queue to test live 6-player matchmaking.",
  val phase: Int = 0
)

private object BackendProbeClient {
  private const val BASE_URL = "http://10.0.2.2:4000"
  private val client = OkHttpClient.Builder()
    .connectTimeout(3, TimeUnit.SECONDS)
    .readTimeout(4, TimeUnit.SECONDS)
    .build()

  suspend fun probeHealthAndCatalog(): BackendProbeUiState = withContext(Dispatchers.IO) {
    try {
      val healthReq = Request.Builder().url("$BASE_URL/health").get().build()
      client.newCall(healthReq).execute().use { res ->
        val bodyStr = res.body?.string().orEmpty()
        if (!res.isSuccessful) {
          return@withContext BackendProbeUiState(
            isHealthy = false,
            statusHeadline = "Backend returned HTTP ${res.code}",
            catalogSummary = bodyStr
          )
        }
        val healthJson = JSONObject(bodyStr)
        val phaseNum = healthJson.optInt("phase", 10)

        val catalogReq = Request.Builder().url("$BASE_URL/api/v1/inventory/catalog").get().build()
        val catalogInfo = client.newCall(catalogReq).execute().use { catRes ->
          if (!catRes.isSuccessful) "Catalog HTTP ${catRes.code}"
          else {
            val catJson = JSONObject(catRes.body?.string().orEmpty())
            val chars = catJson.optJSONArray("characters")?.length() ?: 0
            val cosmetics = catJson.optJSONArray("cosmetics")?.length() ?: 0
            "Catalog live: $chars character models, $cosmetics cosmetic items"
          }
        }

        BackendProbeUiState(
          isHealthy = true,
          statusHeadline = "Backend Online (Phase $phaseNum API Ready)",
          catalogSummary = catalogInfo,
          phase = phaseNum
        )
      }
    } catch (e: Exception) {
      BackendProbeUiState(
        isHealthy = false,
        statusHeadline = "Backend unreachable on 10.0.2.2:4000",
        catalogSummary = "Run backend (`PORT=4000 node backend/dist/main.js`) or check emulator network: ${e.message ?: "connection refused"}"
      )
    }
  }

  suspend fun enqueueQuickMatch(): String = withContext(Dispatchers.IO) {
    try {
      val uid = "emu_${UUID.randomUUID().toString().take(8)}"
      val payload = JSONObject()
        .put("userId", uid)
        .put("displayName", "EmulatorDetective")
        .put("characterId", "det_male_01")
        .toString()

      val req = Request.Builder()
        .url("$BASE_URL/api/v1/matchmaking/quick-match")
        .post(payload.toRequestBody("application/json; charset=utf-8".toMediaType()))
        .build()

      client.newCall(req).execute().use { res ->
        val body = res.body?.string().orEmpty()
        if (!res.isSuccessful) return@withContext "Matchmaking HTTP ${res.code}: $body"
        val json = JSONObject(body)
        val status = json.optString("status")
        val qSize = json.optInt("queueSize", 1)
        "Quick Match -> $status ($qSize/6 players queued as $uid)"
      }
    } catch (e: Exception) {
      "Matchmaking request failed: ${e.message ?: "offline"}"
    }
  }
}

@OptIn(ExperimentalLayoutApi::class)
@Composable
fun LastEvidenceLauncherScreen() {
  val scope = rememberCoroutineScope()
  var probeState by remember { mutableStateOf(BackendProbeUiState(isLoading = true)) }

  fun refreshProbe() {
    scope.launch {
      probeState = probeState.copy(isLoading = true)
      val next = BackendProbeClient.probeHealthAndCatalog()
      probeState = next.copy(queueResponseSummary = probeState.queueResponseSummary)
    }
  }

  LaunchedEffect(Unit) {
    refreshProbe()
  }

  val mansionZones = remember {
    listOf(
      "Main Hall", "Grand Staircase", "Gallery Corridor", "Living Room",
      "Dining Hall", "Kitchen", "Library", "Office", "Safe Vault",
      "Master Bedroom", "Security Room", "Garage", "Garden Courtyard", "Roof Helipad"
    )
  }

  Scaffold(
    contentWindowInsets = WindowInsets.safeDrawing,
    containerColor = MaterialTheme.colorScheme.background
  ) { innerPadding ->
    Box(
      modifier = Modifier
        .fillMaxSize()
        .background(
          Brush.verticalGradient(
            listOf(
              MaterialTheme.colorScheme.background,
              MaterialTheme.colorScheme.surface
            )
          )
        )
        .padding(innerPadding),
      contentAlignment = Alignment.TopCenter
    ) {
      Column(
        modifier = Modifier
          .widthIn(max = 600.dp)
          .fillMaxSize()
          .verticalScroll(rememberScrollState())
          .padding(horizontal = 20.dp, vertical = 16.dp),
        verticalArrangement = Arrangement.spacedBy(16.dp)
      ) {
        // Header Banner
        Row(
          verticalAlignment = Alignment.CenterVertically,
          horizontalArrangement = Arrangement.spacedBy(12.dp)
        ) {
          Surface(
            shape = RoundedCornerShape(14.dp),
            color = MaterialTheme.colorScheme.primaryContainer,
            modifier = Modifier.size(52.dp)
          ) {
            Box(contentAlignment = Alignment.Center) {
              Icon(
                imageVector = Icons.Filled.Fingerprint,
                contentDescription = "The Last Evidence crest",
                tint = MaterialTheme.colorScheme.primary,
                modifier = Modifier.size(30.dp)
              )
            }
          }
          Column {
            Text(
              text = stringResource(R.string.app_name),
              style = MaterialTheme.typography.headlineSmall,
              fontWeight = FontWeight.Bold,
              color = MaterialTheme.colorScheme.onBackground
            )
            Text(
              text = stringResource(R.string.subtitle_tagline),
              style = MaterialTheme.typography.bodySmall,
              color = MaterialTheme.colorScheme.onSurfaceVariant
            )
          }
        }

        // Live Backend Diagnostics Card
        Card(
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surfaceVariant),
          shape = RoundedCornerShape(18.dp),
          modifier = Modifier.fillMaxWidth()
        ) {
          Column(
            modifier = Modifier.padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(10.dp)
          ) {
            Row(
              verticalAlignment = Alignment.CenterVertically,
              horizontalArrangement = Arrangement.spacedBy(8.dp)
            ) {
              Icon(
                imageVector = if (probeState.isHealthy) Icons.Filled.CheckCircle else Icons.Filled.WarningAmber,
                contentDescription = "Backend status indicator",
                tint = if (probeState.isHealthy) MaterialTheme.colorScheme.secondary else MaterialTheme.colorScheme.primary
              )
              Text(
                text = stringResource(R.string.backend_status_title),
                style = MaterialTheme.typography.titleMedium,
                fontWeight = FontWeight.SemiBold
              )
              Spacer(Modifier.weight(1f))
              if (probeState.isLoading) {
                CircularProgressIndicator(modifier = Modifier.size(18.dp), strokeWidth = 2.dp)
              }
            }

            Text(
              text = probeState.statusHeadline,
              style = MaterialTheme.typography.bodyMedium,
              fontWeight = FontWeight.Medium,
              color = MaterialTheme.colorScheme.onSurface
            )
            Text(
              text = probeState.catalogSummary,
              style = MaterialTheme.typography.bodySmall,
              color = MaterialTheme.colorScheme.onSurfaceVariant
            )
            Text(
              text = probeState.queueResponseSummary,
              style = MaterialTheme.typography.bodySmall,
              color = MaterialTheme.colorScheme.secondary
            )

            Row(
              horizontalArrangement = Arrangement.spacedBy(10.dp),
              modifier = Modifier.fillMaxWidth()
            ) {
              Button(
                onClick = { refreshProbe() },
                modifier = Modifier
                  .weight(1f)
                  .testTag("ping_backend_button")
              ) {
                Icon(Icons.Filled.CloudQueue, contentDescription = null, modifier = Modifier.size(18.dp))
                Spacer(Modifier.size(6.dp))
                Text(stringResource(R.string.btn_refresh_backend))
              }
              FilledTonalButton(
                onClick = {
                  scope.launch {
                    val queueMsg = BackendProbeClient.enqueueQuickMatch()
                    probeState = probeState.copy(queueResponseSummary = queueMsg)
                  }
                },
                modifier = Modifier
                  .weight(1f)
                  .testTag("join_queue_button")
              ) {
                Text(stringResource(R.string.btn_test_queue))
              }
            }
          }
        }

        // Unity 6 Export Instructions Card
        Card(
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          shape = RoundedCornerShape(18.dp),
          modifier = Modifier.fillMaxWidth()
        ) {
          Column(
            modifier = Modifier.padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(8.dp)
          ) {
            Row(
              verticalAlignment = Alignment.CenterVertically,
              horizontalArrangement = Arrangement.spacedBy(8.dp)
            ) {
              Icon(
                imageVector = Icons.Filled.Security,
                contentDescription = "Unity build notice",
                tint = MaterialTheme.colorScheme.primary
              )
              Text(
                text = stringResource(R.string.unity_notice_title),
                style = MaterialTheme.typography.titleMedium,
                fontWeight = FontWeight.SemiBold
              )
            }
            Text(
              text = stringResource(R.string.unity_notice_body),
              style = MaterialTheme.typography.bodySmall,
              color = MaterialTheme.colorScheme.onSurfaceVariant
            )
          }
        }

        // Billionaire Mansion Overview
        Text(
          text = stringResource(R.string.mansion_overview_title),
          style = MaterialTheme.typography.titleSmall,
          fontWeight = FontWeight.SemiBold,
          color = MaterialTheme.colorScheme.primary
        )
        FlowRow(
          horizontalArrangement = Arrangement.spacedBy(8.dp),
          verticalArrangement = Arrangement.spacedBy(6.dp)
        ) {
          mansionZones.forEach { zone ->
            Surface(
              shape = RoundedCornerShape(8.dp),
              color = MaterialTheme.colorScheme.surfaceVariant
            ) {
              Text(
                text = zone,
                style = MaterialTheme.typography.labelSmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                modifier = Modifier.padding(horizontal = 10.dp, vertical = 6.dp)
              )
            }
          }
        }
      }
    }
  }
}
