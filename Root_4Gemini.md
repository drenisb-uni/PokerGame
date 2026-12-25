# Workspace Scope & Guardrails

## Hard Directory Boundary
- **Allowed working directory (Read/Write):** `client/` (the Unity client project) ONLY.
- **Forbidden directories (Do Not Modify):** Everything outside `client/` — including server code, backend services, shared contracts, infrastructure, CI/CD, and root configuration files.
- Never create, edit, move, rename, or delete any file outside `client/`.
- Do not run build, package, or test commands targeting the server or root workspace.

## Required Next Step
Before inspecting code or making any plan, read `client/GEMINI.md` and strictly follow all Unity and UI-only constraints defined there.

## Enforcement
- If a task appears to require changes outside `client/`, **stop and ask the user** instead of editing out-of-scope files.
- Before editing any files, list the exact relative paths you intend to create or modify and verify every path starts with `client/`.