using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using PokerGame.Client.Core.Models;
using PokerGame.Client.Core.Services;
using UnityEngine;

namespace PokerGame.Client.Networking
{
    public sealed class AuthLoginResult
    {
        public bool Success { get; }
        public PlayerProfileDto Profile { get; }
        public string ErrorMessage { get; }

        public AuthLoginResult(bool success, PlayerProfileDto profile, string errorMessage)
        {
            Success = success;
            Profile = profile;
            ErrorMessage = errorMessage;
        }
    }

    public sealed class AuthActionResult
    {
        public bool Success { get; }
        public string Message { get; }

        public AuthActionResult(bool success, string message)
        {
            Success = success;
            Message = message;
        }
    }

    /// <summary>
    /// Async HTTP client for authentication endpoints exposed by poker-server (port 8080).
    /// </summary>
    public class AuthNetworkClient
    {
        private static readonly HttpClient SharedHttpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(10)
        };

        private readonly string _serverBaseUrl;

        public AuthNetworkClient(string serverBaseUrl = "http://localhost:8080/api/auth")
        {
            _serverBaseUrl = string.IsNullOrWhiteSpace(serverBaseUrl)
                ? "http://localhost:8080/api/auth"
                : serverBaseUrl.TrimEnd('/');
        }

        /// <summary>
        /// Authenticates via POST /api/auth/login, captures the Bearer JWT and PlayerProfileDTO into GameContext.
        /// </summary>
        public async Task<AuthLoginResult> LoginAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            {
                return new AuthLoginResult(false, null, "Username and password are required.");
            }

            try
            {
                var dto = new LoginRequestDto(username.Trim(), password);
                string jsonBody = JsonConvert.SerializeObject(dto);
                using var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                using HttpResponseMessage response = await SharedHttpClient.PostAsync($"{_serverBaseUrl}/login", content);
                string body = await response.Content.ReadAsStringAsync();

                if (response.StatusCode == HttpStatusCode.OK)
                {
                    string jwtToken = ExtractBearerToken(response);
                    if (string.IsNullOrWhiteSpace(jwtToken))
                    {
                        Debug.LogError("[AuthClient] Login succeeded without Authorization Bearer header.");
                        return new AuthLoginResult(false, null, "Server did not return an auth token.");
                    }

                    var profile = JsonConvert.DeserializeObject<PlayerProfileDto>(body);
                    if (profile == null || string.IsNullOrWhiteSpace(profile.Username))
                    {
                        return new AuthLoginResult(false, null, "Failed to parse player profile from server.");
                    }

                    GameContext.JwtToken = jwtToken;
                    GameContext.SetPlayerProfile(profile);
                    Debug.Log($"[AuthClient] Login succeeded for '{profile.Username}' (id: {profile.Id}).");
                    return new AuthLoginResult(true, profile, null);
                }

                string errorMsg = string.IsNullOrWhiteSpace(body)
                    ? $"Login failed ({(int)response.StatusCode})."
                    : body.Trim();
                return new AuthLoginResult(false, null, errorMsg);
            }
            catch (TaskCanceledException)
            {
                return new AuthLoginResult(false, null, $"Auth server timed out at {_serverBaseUrl}.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AuthClient] Login error: {ex.Message}");
                return new AuthLoginResult(false, null, $"Cannot reach auth server ({ex.Message}).");
            }
        }

        /// <summary>
        /// Registers a new player via POST /api/auth/register (expects HTTP 201 Created).
        /// </summary>
        public async Task<AuthActionResult> RegisterAsync(string username, string email, string password)
        {
            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrEmpty(password))
            {
                return new AuthActionResult(false, "Username, email, and password are required.");
            }

            try
            {
                var dto = new RegisterRequestDto(username.Trim(), email.Trim(), password);
                string jsonBody = JsonConvert.SerializeObject(dto);
                using var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                using HttpResponseMessage response = await SharedHttpClient.PostAsync($"{_serverBaseUrl}/register", content);
                string body = await response.Content.ReadAsStringAsync();

                if (response.StatusCode == HttpStatusCode.Created)
                {
                    Debug.Log($"[AuthClient] Registered user '{dto.Username}'.");
                    return new AuthActionResult(true, "Registration succeeded! You can now log in.");
                }

                string errorMsg = string.IsNullOrWhiteSpace(body)
                    ? $"Registration failed ({(int)response.StatusCode})."
                    : body.Trim();
                return new AuthActionResult(false, errorMsg);
            }
            catch (TaskCanceledException)
            {
                return new AuthActionResult(false, $"Auth server timed out at {_serverBaseUrl}.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AuthClient] Registration error: {ex.Message}");
                return new AuthActionResult(false, $"Cannot reach auth server ({ex.Message}).");
            }
        }

        /// <summary>
        /// Calls POST /api/auth/forgot-password. Note: this route is not currently mounted in ServerApp.java.
        /// </summary>
        public async Task<AuthActionResult> RequestPasswordResetAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                return new AuthActionResult(false, "Username is required.");
            }

            try
            {
                var dto = new ForgotPasswordRequestDto(username.Trim());
                string jsonBody = JsonConvert.SerializeObject(dto);
                using var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                using HttpResponseMessage response = await SharedHttpClient.PostAsync($"{_serverBaseUrl}/forgot-password", content);
                string body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return new AuthActionResult(true, string.IsNullOrWhiteSpace(body) ? "Reset requested." : body.Trim());
                }

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return new AuthActionResult(false, "Password reset endpoint is not enabled on the server.");
                }

                return new AuthActionResult(false, string.IsNullOrWhiteSpace(body) ? $"Reset failed ({(int)response.StatusCode})." : body.Trim());
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AuthClient] Password reset error: {ex.Message}");
                return new AuthActionResult(false, $"Cannot reach auth server ({ex.Message}).");
            }
        }

        private static string ExtractBearerToken(HttpResponseMessage response)
        {
            if (!response.Headers.TryGetValues("Authorization", out var headerValues))
            {
                return null;
            }

            foreach (string value in headerValues)
            {
                if (!string.IsNullOrWhiteSpace(value) &&
                    value.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    return value.Substring("Bearer ".Length).Trim();
                }
            }

            return null;
        }
    }
}
