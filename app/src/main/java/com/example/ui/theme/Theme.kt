package com.example.ui.theme

import android.os.Build
import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.dynamicDarkColorScheme
import androidx.compose.material3.dynamicLightColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalContext

private val MansionDarkColorScheme = darkColorScheme(
  primary = Color(0xFFE2B857),
  onPrimary = Color(0xFF1E1705),
  primaryContainer = Color(0xFF3E3010),
  onPrimaryContainer = Color(0xFFFBE6A2),
  secondary = Color(0xFF5EEAD4),
  onSecondary = Color(0xFF042F2E),
  background = Color(0xFF0D1117),
  onBackground = Color(0xFFE6EDF3),
  surface = Color(0xFF161B22),
  onSurface = Color(0xFFE6EDF3),
  surfaceVariant = Color(0xFF21262D),
  onSurfaceVariant = Color(0xFFA5B1C2)
)

private val MansionLightColorScheme = lightColorScheme(
  primary = Color(0xFF8C6200),
  onPrimary = Color.White,
  secondary = Color(0xFF0F766E),
  background = Color(0xFFF6F8FA),
  surface = Color.White
)

@Composable
fun MyApplicationTheme(
  darkTheme: Boolean = true,
  dynamicColor: Boolean = false,
  content: @Composable () -> Unit,
) {
  val colorScheme =
    when {
      dynamicColor && Build.VERSION.SDK_INT >= Build.VERSION_CODES.S -> {
        val context = LocalContext.current
        if (darkTheme) dynamicDarkColorScheme(context) else dynamicLightColorScheme(context)
      }
      darkTheme -> MansionDarkColorScheme
      else -> MansionLightColorScheme
    }

  MaterialTheme(colorScheme = colorScheme, typography = Typography, content = content)
}
