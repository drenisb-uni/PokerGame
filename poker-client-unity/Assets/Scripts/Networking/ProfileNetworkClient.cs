using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Newtonsoft.Json;
using PokerGame.Client.Core.Models;
using PokerGame.Client.Core.Services;
using UnityEngine;

namespace PokerGame.Client.Networking
{
    /// <summary>
    /// Async HTTP client for player profile and recent-hand lookup endpoints.
    /// Note: /api/profile/* routes are not mounted in the current ServerApp.java; 404 responses are handled gracefully.
    /// </summary>
    public class ProfileNetworkClient
    {
        private static readonly HttpClient SharedHttpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(10)
        };

        private readonly string _serverBaseUrl;

        public ProfileNetworkClient(string serverBaseUrl = "http://localhost:8080/api/profile")
        {
            _serverBaseUrl = string.IsNullOrWhiteSpace(serverBaseUrl)
                ? "http://localhost:8080/api/profile"
                : serverBaseUrl.TrimEnd('/');
        }

        public async Task<PlayerProfileDto> LoadProfileAsync(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId))
            {
                return null;
            }

            try
            {
                string encodedId = Uri.EscapeDataString(playerId);
                using var request = BuildGetRequest($"{_serverBaseUrl}/{encodedId}");
                using HttpResponseMessage response = await SharedHttpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                string body = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<PlayerProfileDto>(body);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ProfileClient] Could not load profile: {ex.Message}");
                return null;
            }
        }

        public async Task<List<PlayerHandResultDto>> LoadRecentHandsAsync(string playerId, int limit = 25)
        {
            if (string.IsNullOrWhiteSpace(playerId) || limit <= 0)
            {
                return new List<PlayerHandResultDto>();
            }

            try
            {
                string encodedId = Uri.EscapeDataString(playerId);
                using var request = BuildGetRequest($"{_serverBaseUrl}/{encodedId}/recent-hands?limit={limit}");
                using HttpResponseMessage response = await SharedHttpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    return new List<PlayerHandResultDto>();
                }

                string body = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<List<PlayerHandResultDto>>(body) ?? new List<PlayerHandResultDto>();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ProfileClient] Could not load recent hands: {ex.Message}");
                return new List<PlayerHandResultDto>();
            }
        }

        private static HttpRequestMessage BuildGetRequest(string url)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (!string.IsNullOrWhiteSpace(GameContext.JwtToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", GameContext.JwtToken);
            }
            return request;
        }
    }
}
