using System;
using System.Threading.Tasks;
using PokerGame.Client.Core.Services;
using PokerGame.Client.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PokerGame.Client.View
{
    /// <summary>
    /// uGUI + TextMeshPro controller for LoginScene (Login and Register tabs + WebSocket handshake).
    /// </summary>
    public class LoginControllerUI : MonoBehaviour
    {
        [Header("Mode Switching")]
        [SerializeField] private GameObject loginPanel;
        [SerializeField] private GameObject registerPanel;
        [SerializeField] private Button showLoginTabButton;
        [SerializeField] private Button showRegisterTabButton;

        [Header("Login Controls")]
        [SerializeField] private TMP_InputField loginUsernameInput;
        [SerializeField] private TMP_InputField loginPasswordInput;
        [SerializeField] private Button loginButton;

        [Header("Register Controls")]
        [SerializeField] private TMP_InputField regUsernameInput;
        [SerializeField] private TMP_InputField regEmailInput;
        [SerializeField] private TMP_InputField regPasswordInput;
        [SerializeField] private TMP_InputField regRepeatPasswordInput;
        [SerializeField] private Button registerButton;

        [Header("Feedback")]
        [SerializeField] private TMP_Text statusText;

        private readonly AuthNetworkClient _authClient = new AuthNetworkClient();
        private bool _isBusy;

        private void Awake()
        {
            AppBootstrap.EnsureExists();

            if (showLoginTabButton != null) showLoginTabButton.onClick.AddListener(ShowLoginMode);
            if (showRegisterTabButton != null) showRegisterTabButton.onClick.AddListener(ShowRegisterMode);
            if (loginButton != null) loginButton.onClick.AddListener(OnLoginClicked);
            if (registerButton != null) registerButton.onClick.AddListener(OnRegisterClicked);

            ShowLoginMode();
            SetStatus("Sign in or create an account to play.", false);
        }

        private void OnDestroy()
        {
            if (showLoginTabButton != null) showLoginTabButton.onClick.RemoveListener(ShowLoginMode);
            if (showRegisterTabButton != null) showRegisterTabButton.onClick.RemoveListener(ShowRegisterMode);
            if (loginButton != null) loginButton.onClick.RemoveListener(OnLoginClicked);
            if (registerButton != null) registerButton.onClick.RemoveListener(OnRegisterClicked);
        }

        public void ShowLoginMode()
        {
            if (loginPanel != null) loginPanel.SetActive(true);
            if (registerPanel != null) registerPanel.SetActive(false);
            if (showLoginTabButton != null) showLoginTabButton.interactable = false;
            if (showRegisterTabButton != null) showRegisterTabButton.interactable = true;
        }

        public void ShowRegisterMode()
        {
            if (loginPanel != null) loginPanel.SetActive(false);
            if (registerPanel != null) registerPanel.SetActive(true);
            if (showLoginTabButton != null) showLoginTabButton.interactable = true;
            if (showRegisterTabButton != null) showRegisterTabButton.interactable = false;
        }

        private async void OnLoginClicked()
        {
            if (_isBusy) return;

            string username = loginUsernameInput != null ? loginUsernameInput.text.Trim() : string.Empty;
            string password = loginPasswordInput != null ? loginPasswordInput.text : string.Empty;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                SetStatus("Username and password are required.", true);
                return;
            }

            SetBusy(true, "Signing in...");
            try
            {
                AuthLoginResult loginResult = await _authClient.LoginAsync(username, password);
                if (!loginResult.Success)
                {
                    SetStatus(loginResult.ErrorMessage, true);
                    return;
                }

                SetStatus("Connecting to WebSocket game server...", false);
                string wsUri = PokerWebSocketClient.BuildServerUri(GameContext.JwtToken, GameContext.DefaultBuyIn);
                bool wsConnected = await PokerWebSocketClient.ConnectAsync(wsUri);

                if (!wsConnected)
                {
                    SetStatus("Authenticated, but could not connect to WebSocket server (:8081).", true);
                    return;
                }

                SceneNavigationService.LoadLobby();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LoginUI] Unexpected error during login: {ex}");
                SetStatus($"Unexpected error: {ex.Message}", true);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void OnRegisterClicked()
        {
            if (_isBusy) return;

            string username = regUsernameInput != null ? regUsernameInput.text.Trim() : string.Empty;
            string email = regEmailInput != null ? regEmailInput.text.Trim() : string.Empty;
            string password = regPasswordInput != null ? regPasswordInput.text : string.Empty;
            string repeat = regRepeatPasswordInput != null ? regRepeatPasswordInput.text : string.Empty;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                SetStatus("All registration fields are required.", true);
                return;
            }

            if (!email.Contains("@"))
            {
                SetStatus("Please enter a valid email address.", true);
                return;
            }

            if (password.Length < 6)
            {
                SetStatus("Password must be at least 6 characters.", true);
                return;
            }

            if (!string.Equals(password, repeat, StringComparison.Ordinal))
            {
                SetStatus("Passwords do not match.", true);
                return;
            }

            SetBusy(true, "Creating account...");
            try
            {
                AuthActionResult result = await _authClient.RegisterAsync(username, email, password);
                if (!result.Success)
                {
                    SetStatus(result.Message, true);
                    return;
                }

                if (loginUsernameInput != null) loginUsernameInput.text = username;
                if (loginPasswordInput != null) loginPasswordInput.text = string.Empty;
                ShowLoginMode();
                SetStatus(result.Message, false);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LoginUI] Unexpected error during registration: {ex}");
                SetStatus($"Unexpected error: {ex.Message}", true);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void SetBusy(bool busy, string statusMessage = null)
        {
            _isBusy = busy;
            if (loginButton != null) loginButton.interactable = !busy;
            if (registerButton != null) registerButton.interactable = !busy;

            if (statusMessage != null)
            {
                SetStatus(statusMessage, false);
            }
        }

        private void SetStatus(string message, bool isError)
        {
            if (statusText == null) return;
            statusText.text = message;
            statusText.color = isError ? new Color(1f, 0.42f, 0.42f) : new Color(0.86f, 0.92f, 0.98f);
        }
    }
}
