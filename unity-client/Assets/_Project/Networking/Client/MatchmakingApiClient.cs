using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Networking.Client
{
    /// <summary>
    /// Client HTTP bridge for Backend Matchmaking & Private Room endpoints (/api/v1/matchmaking/*).
    /// </summary>
    public sealed class MatchmakingApiClient : MonoBehaviour
    {
        [SerializeField] private string baseUrl = "http://localhost:8080/api/v1/matchmaking";

        private string _firebaseIdToken;

        public void SetAuthToken(string idToken)
        {
            _firebaseIdToken = idToken;
        }

        public async Task<string> EnqueueQuickMatchAsync(string characterId)
        {
            string body = $"{{\"mode\":\"CLASSIC_MULTIPLAYER\",\"characterId\":\"{EscapeJson(characterId)}\"}}";
            return await SendJsonRequestAsync($"{baseUrl}/quick-match", "POST", body);
        }

        public async Task<string> CreatePrivateRoomAsync(string characterId, float durationMinutes = 25f)
        {
            string body = $"{{\"characterId\":\"{EscapeJson(characterId)}\",\"durationMinutes\":{durationMinutes}}}";
            return await SendJsonRequestAsync($"{baseUrl}/private-rooms", "POST", body);
        }

        public async Task<string> JoinPrivateRoomAsync(string roomCode, string characterId)
        {
            string body = $"{{\"roomCode\":\"{EscapeJson(roomCode)}\",\"characterId\":\"{EscapeJson(characterId)}\"}}";
            return await SendJsonRequestAsync($"{baseUrl}/private-rooms/join", "POST", body);
        }

        public async Task<string> SetReadyAsync(string roomId, bool isReady)
        {
            string body = $"{{\"isReady\":{(isReady ? "true" : "false")}}}";
            return await SendJsonRequestAsync($"{baseUrl}/rooms/{EscapeJson(roomId)}/ready", "POST", body);
        }

        public async Task<string> RequestReconnectTicketAsync(string matchId)
        {
            string body = $"{{\"matchId\":\"{EscapeJson(matchId)}\"}}";
            return await SendJsonRequestAsync($"{baseUrl}/reconnect", "POST", body);
        }

        private async Task<string> SendJsonRequestAsync(string url, string method, string jsonBody)
        {
            using var request = new UnityWebRequest(url, method);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            if (!string.IsNullOrEmpty(_firebaseIdToken))
            {
                request.SetRequestHeader("Authorization", $"Bearer {_firebaseIdToken}");
            }

            UnityWebRequestAsyncOperation op = request.SendWebRequest();
            while (!op.isDone)
            {
                await Task.Yield();
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                throw new InvalidOperationException($"Matchmaking HTTP {request.responseCode}: {request.error}");
            }

            return request.downloadHandler.text;
        }

        private static string EscapeJson(string input)
        {
            return string.IsNullOrEmpty(input) ? string.Empty : input.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
