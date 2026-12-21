# Poker Monorepo Rules

## Hard Boundaries
- **DO NOT MODIFY** any file inside `poker-server/`, `poker-common/`, or `poker-client/` unless I explicitly ask for a backend change.
- Treat `poker-server/` and `poker-common/` as the **single source of truth** for REST endpoints, WebSocket URI parameters, DTO field names, and message event types.
- Always inspect the actual Java DTOs and server handlers before creating or updating C# equivalents. Never guess JSON keys.

## Architecture Reference
- For full system flows, threading, and historical bug context, read `PROJECT_CONTEXT.md` at the repo root before making architectural decisions.

## Core Invariants
- The server is 100% authoritative; never trust client-supplied usernames or balances for game rules.
- Preserve the defensive hole-card cache pattern on the client: a public `TABLE_SNAPSHOT` containing `"HIDDEN"` must never overwrite already-received local hole cards until the hand ends (`WAITING_FOR_PLAYERS`, `HAND_OVER`, or `SHOWDOWN`).