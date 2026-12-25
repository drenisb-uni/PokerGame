# Unity Client — UI-Only Agent Rules

## Scope: UI Layer Only
Your sole responsibility in this Unity project is designing, building, and wiring the **user interface**.

### Allowed (Create / Modify)
- Dedicated UI scripts under `Assets/Scripts/UI/` (or the project's existing UI scripts folder).
- UI prefabs, Canvas layouts, UI Toolkit files (`.uxml`, `.uss`), UI animations, and UI-specific shaders/materials.
- UI visual assets (minimal vector sprites, procedural UI graphics, icons, card art) placed inside a dedicated UI assets folder (e.g., `Assets/UI/`).
- Thin UI presenter/adapter scripts that connect the new UI to existing client events.
- A standalone UI preview/sandbox scene (e.g., `Assets/Scenes/PokerUIPreview.unity`) for testing states and swipe gestures without altering main gameplay scenes.

### Forbidden (Strictly Read-Only — Do Not Modify)
- **Game logic & rules:** Hand evaluation, betting rules, turn validation, state machines, card/deck logic.
- **Networking & backend:** Network managers, sockets, RPCs, HTTP/API clients, DTOs, authentication, serialization.
- **Core architecture:** Entry points, dependency injection/service locators, audio/save systems, third-party plugins.
- **Project configuration:** `ProjectSettings/`, `Packages/manifest.json`, and `Packages/packages-lock.json` (do **not** add, remove, or upgrade Unity packages without explicit user approval).
- **Meta files:** Never manually delete, alter, or regenerate existing `.meta` GUIDs.

## Integration Rules
1. **Read-Only Discovery:** You may *read* existing client controllers, models, and event definitions to understand what data and callbacks are available.
2. **Decoupled Binding:** Connect the UI to gameplay strictly through C# events, interfaces, or a thin UI adapter class. Never refactor or alter existing gameplay or networking scripts to accommodate the UI.
3. **Zero Breaking Changes:** If an existing controller does not expose an event or property the UI needs, stub the hook inside the UI adapter with a clear `// TODO:` comment and notify the user rather than modifying the core controller.
4. **Scene Safety:** Prefer building modular UI prefabs over editing complex existing `.unity` scene files directly, to avoid YAML merge conflicts or broken references.

## Pre-Flight Verification
Before writing or editing files, briefly state:
1. Which existing client files you read (read-only) to understand the interface.
2. The exact list of UI file paths you will create or modify inside `client/Assets/`.
3. Confirmation that no gameplay, networking, or project settings files will be touched.