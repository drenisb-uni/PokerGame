# Unity Client Rules (`poker-client-unity`)

## Technical Stack & Packages
- **JSON:** Always use `Newtonsoft.Json` (`[JsonProperty("camelCase")]`, `JObject`, `JArray`). Never use `UnityEngine.JsonUtility` for server DTOs or dictionaries.
- **C# Compatibility:** Use standard `[Serializable]` classes (not C# `record` types) to avoid Unity `IsExternalInit` compiler errors.
- **WebSockets:** Use `endel/NativeWebSocket` (`com.endel.nativewebsocket`) and dispatch `DispatchMessageQueue()` from a persistent `AppBootstrap` MonoBehaviour in `Update()`.
- **UI:** Use uGUI + TextMeshPro (`TMPro`) for the prototype.

## Threading & Lifecycle
- Any callback originating from WebSocket or async network code that touches Unity APIs (`SceneManager`, UI text, buttons, `GameObject`) MUST be marshalled via `UnityMainThreadDispatcher.Enqueue(...)`.
- Never use `async void` inside service/API classes; use `async Task` (only UI button click handlers may use `async void` with try/catch).
- Every `EventBus.Subscribe` call in a `MonoBehaviour` or handler MUST have a matching `EventBus.Unsubscribe` in `OnDisable()` or `Dispose()`.

## Directory Layout
Place all generated scripts strictly under:
- `Assets/Scripts/Core/Models/` (DTOs & domain models)
- `Assets/Scripts/Core/Services/` (`GameContext`, `AppBootstrap`, `SceneNavigationService`)
- `Assets/Scripts/Core/Utils/` (`EventBus`, `CardParser`, `UnityMainThreadDispatcher`)
- `Assets/Scripts/Networking/` (`AuthNetworkClient`, `ProfileNetworkClient`, `PokerWebSocketClient`, `WebSocketClientApi`, `TableNetworkMessageHandler`)
- `Assets/Scripts/View/` (UI Controllers)
- `Assets/Editor/` (Editor tooling / scene builders)