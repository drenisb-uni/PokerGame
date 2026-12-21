# Multiplayer Texas Hold'em Poker Engine

A real-time, server-authoritative **No-Limit Texas Hold'em** multiplayer poker platform supporting concurrent human players and adaptive AI bots. The system is built as a monorepo with an authoritative **Java 21** backend and a **Unity (C#)** client (replacing the legacy JavaFX desktop client).

---

## Table of Contents

- [Quick Start](#quick-start)
- [Monorepo Structure](#monorepo-structure)
- [Technology Stack](#technology-stack)
- [High-Level Architecture](#high-level-architecture)
- [Core Architectural Decisions](#core-architectural-decisions)
- [Module Breakdown](#module-breakdown)
- [Core Components](#core-components)
- [Game Flow Lifecycle](#game-flow-lifecycle)
- [Concurrency & State Management](#concurrency--state-management)
- [Solved Edge Cases & Security](#solved-edge-cases--security)
- [Design Patterns](#design-patterns)
- [Testing Strategy](#testing-strategy)
- [Roadmap](#roadmap)

---

## Quick Start

### Prerequisites
- **Java 21+**
- **Maven 3.8+**
- **MySQL 8.0+** (local or Docker)
- **Unity 2022.3 LTS+** *(for `poker-client-unity`)*

### 1. Clone & Build the Java Modules
```bash
git clone https://github.com/drenisb-uni/PokerGame.git
cd PokerGame
mvn clean install
```

### 2. Configure the Database
Update `poker-server/src/main/resources/application.properties` with your MySQL credentials. Connection pooling is managed automatically via **HikariCP**.

### 3. Start the Authoritative Server
```bash
cd poker-server
mvn exec:java -Dexec.mainClass="pokergame.server.ServerApp"
```
- **REST Auth API:** `http://localhost:8080`
- **WebSocket Game Server:** `ws://localhost:8081`

### 4. Launch a Client

**Option A: Unity Client (Active)**
1. Open `poker-client-unity/` in Unity Hub.
2. Ensure `com.unity.nuget.newtonsoft-json` and `com.endel.nativewebsocket` are installed via Package Manager.
3. Open `LoginScene` and press **Play**.

**Option B: Legacy JavaFX Client (Reference)**
```bash
cd poker-client
mvn javafx:run -DmainClass="pokergame.client.Launcher"
```
*(Run in multiple terminal windows to simulate multiple human players at the same table.)*

---

## Monorepo Structure

```text
PokerGame/
├── poker-common/        # Shared DTOs, Commands, GameState enums, and domain models
├── poker-server/        # Authoritative Java backend (Actor engine, Bot AI, Javalin, WebSockets)
├── poker-client-unity/  # Active Unity (C#) multiplayer client
└── poker-client/        # Legacy JavaFX desktop client (kept for reference)
```

```mermaid
flowchart LR
    Common[poker-common]
    Server[poker-server]
    JavaFX[poker-client - Legacy]
    Unity[poker-client-unity - Active]

    Server --> Common
    JavaFX --> Common
    Unity -.->|JSON / WebSocket Contract| Server
```

---

## Technology Stack

| Layer | Technology | Purpose |
| :--- | :--- | :--- |
| **Backend Runtime** | Java 21, Maven | Multi-module backend, records, concurrency primitives |
| **HTTP / Auth API** | Javalin (Port `8080`) | Stateless login, registration, profile lookup, JWT issuance |
| **Real-Time Transport** | `org.java-websocket` (Port `8081`) | Low-latency bidirectional gameplay frames |
| **Serialization** | Jackson + `JavaTimeModule` (Java) / `Newtonsoft.Json` (C#) | Cross-boundary JSON envelope & DTO serialization |
| **Database** | MySQL 8 + HikariCP | Persistent player profiles, bankrolls, and hand history |
| **Active Client** | Unity (C#), `NativeWebSocket`, uGUI / TMP | Cross-platform real-time game client |
| **Legacy Client** | JavaFX | Original desktop client prototype |

---

## High-Level Architecture

The backend is designed as a **Layered, Event-Driven Actor System** where the server is the single source of truth for all game rules, card decks, and chip balances.

```mermaid
flowchart TB
    subgraph Client ["Client Layer (Unity C# / Legacy JavaFX)"]
        UI["UI Controllers (Login / Lobby / GameTable)"]
        Handler["TableNetworkMessageHandler (Delta Router & Card Cache)"]
        EB["EventBus (Pub/Sub)"]
        HTTP["Auth & Profile HTTP Client"]
        WS["WebSocket Client"]

        UI <--> Handler
        Handler <--> EB
        EB <--> WS
        UI --> HTTP
    end

    subgraph Server ["Authoritative Backend (poker-server)"]
        subgraph Network ["Networking & Routing"]
            Javalin["Javalin REST API (:8080)"]
            WSS["PokerWebSocketServer (:8081)"]
            Session["SessionManager (Room Rosters)"]
            WSS <--> Session
        end

        subgraph ActorBoundary ["TableActor Concurrency Boundary (1 per Table)"]
            Mailbox["Mailbox Queue (BlockingQueue)"]
            Actor["TableActor (Single-Writer Thread)"]
            Engine["PokerGameEngine (State Machine)"]
            Pot["BettingPot"]
            Ranker["HandRanker"]

            Mailbox --> Actor --> Engine
            Engine <--> Pot
            Engine --> Ranker
        end

        subgraph Bots ["Asynchronous AI Subsystem"]
            BotMgr["BotManager (IGameEventListener)"]
            BotBrain["BotBrain & OpponentProfile"]
            BotMgr --> BotBrain
        end

        subgraph Persistence ["Persistence"]
            Repo["SqlPlayerRepository"]
            DB[("MySQL + HikariCP")]
            Repo --> DB
        end
    end

    HTTP -->|1. Login / Register| Javalin
    Javalin --> Repo
    WS <-->|2. GameMessageDTO| WSS
    WSS -->|3. PlayerActionMessage| Mailbox
    Engine -->|4. State Events| BotMgr
    BotBrain -->|5. Bot Command| Mailbox
    Engine -->|6. Snapshots & Deltas| WSS
    WSS -->|7. Masked / Targeted Payloads| WS
```

---

## Core Architectural Decisions

1. **Dual-Port Networking (`8080` HTTP / `8081` WebSocket):**
   Isolates expensive authentication operations (Bcrypt hashing, SQL queries) from the low-latency real-time WebSocket game loop.
2. **Actor Model Isolation (`TableActor`):**
   Every poker table runs inside a dedicated `TableActor` with a thread-safe mailbox queue. Concurrent WebSocket threads enqueue immutable `ActorMessage` objects and return immediately, while a single actor thread mutates `PokerGameEngine` sequentially—eliminating betting race conditions.
3. **Envelope & Delta Protocol (`GameMessageDTO`):**
   All WebSocket frames use a unified `{ "type": "...", "payload": { ... } }` envelope. Initial table hydration uses snapshots (`TABLE_SNAPSHOT`, `TARGETED_SNAPSHOT`), while live gameplay uses surgical delta events (`HOLE_CARDS_DEALT`, `POT_UPDATED`, `PLAYER_CHIPS_UPDATED`, `COMMUNITY_CARDS`, `PLAYER_TURN`).
4. **Server-Side Privacy Masking:**
   Opponent hole cards are stripped and replaced with `"HIDDEN"` on the server before serialization. Clients never receive opponent card data until a legitimate `SHOWDOWN`.
5. **Client-Side Defensive Card Cache:**
   `TableNetworkMessageHandler` caches the local player's dealt hole cards (`myCachedHoleCards`) to prevent delayed public `TABLE_SNAPSHOT` broadcasts from overwriting visible local cards with `"HIDDEN"`.
6. **Thread-Safe UI Marshalling:**
   Background WebSocket threads never mutate UI elements directly. Network frames publish to an internal `EventBus` and marshal UI updates onto the main thread (`UnityMainThreadDispatcher.Enqueue` in Unity, `Platform.runLater` in JavaFX).

---

## Module Breakdown

- **`poker-common`:** Shared, immutable DTOs (`GameMessageDTO`, `PlayerProfileDTO`, `HandActionDTO`, `LoginRequestDTO`), `GameState` enum, and `PlayerCommand` interfaces.
- **`poker-server`:** Authoritative game engine (`engine/`), actor concurrency (`engine/actor/`), WebSocket/HTTP networking (`network/`, `service/`), adaptive AI (`bot/`), and HikariCP/SQL persistence (`dbinfrastructure/`).
- **`poker-client-unity`:** Modern Unity C# client implementing `NativeWebSocket`, `Newtonsoft.Json`, `EventBus`, `TableNetworkMessageHandler`, and uGUI/TMP views.
- **`poker-client`:** Legacy JavaFX desktop client maintained as a behavioral reference during migration.

---

## Core Components

| Component | Module | Responsibility |
| :--- | :--- | :--- |
| **`TableActor`** | `poker-server` | Thread-confined mailbox processor isolating a single poker table's state mutations. |
| **`PokerGameEngine`** | `poker-server` | Authoritative Texas Hold'em state machine, turn validation, blind posting, and pot awards. |
| **`SessionManager`** | `poker-server` | Thread-safe mapping of authenticated usernames to active WebSockets and table rosters. |
| **`BettingPot`** | `poker-server` | Tracks round bets, total pot size, and call thresholds. |
| **`HandRanker`** | `poker-server` | Stateless 7-card evaluator computing the best 5-card hand and resolving kickers/ties. |
| **`BotManager` & `BotBrain`** | `poker-server` | Event-driven AI using `ScheduledExecutorService` and `OpponentProfile` tracking; cancels pending timers on room teardown. |
| **`TableNetworkMessageHandler`** | `client` | Routes incoming `EventBus` messages to UI controllers and protects local hole cards via caching. |

---

## Game Flow Lifecycle

```text
[JOIN TABLE] ──► [START HAND] ──► [DEAL HOLE CARDS] ──► [PRE-FLOP]
                                                             │
[SHOWDOWN] ◄── [RIVER] ◄── [TURN] ◄── [FLOP] ◄───────────────┘
     │
[POT DISTRIBUTION] ──► [CLEANUP & NEXT HAND]
```

1. **Seating:** Client connects with a valid JWT. `SessionManager` binds the player to the room roster synchronously *before* `TableActor` seats them, preventing dropped initial snapshots.
2. **Blinds & Deal:** Dealer button rotates, blinds are posted to `BettingPot`, and a shuffled 52-card deck deals private hole cards via targeted messages.
3. **Betting Rounds:** `GameState` advances sequentially (`PRE_FLOP` → `FLOP` → `TURN` → `RIVER`). Out-of-turn or mathematically invalid actions are rejected by the engine.
4. **Showdown & Payout:** `HandRanker` evaluates remaining hands, `BettingPot` distributes chips (splitting ties evenly), balances persist to MySQL, and pending bot timers are cleared before the next hand begins.

---

## Concurrency & State Management

- **Single-Writer Principle:** Only a table's `TableActor` thread mutates `PokerGameEngine`, `BettingPot`, and `GameState`.
- **Finite State Machine:** Valid transitions are strictly enforced (`WAITING_FOR_PLAYERS` → `PRE_FLOP` → `FLOP` → `TURN` → `RIVER` → `SHOWDOWN` → `HAND_OVER`).
- **Player Status Masking:** Players marked `FOLDED` or `ALL_IN` are automatically skipped by turn traversal and blocked from issuing further betting commands during the hand.

---

## Solved Edge Cases & Security

- **Dropped Initial Snapshots:** Fixed by registering players in `SessionManager` room rosters synchronously *before* dispatching join commands to `TableActor`.
- **Race Conditions Overwriting Hole Cards:** Fixed by introducing a client-side `myCachedHoleCards` protection layer in `TableNetworkMessageHandler` so late `TABLE_SNAPSHOT` frames cannot mask local cards.
- **Zombie Bot Timers:** Fixed by tracking `ScheduledFuture<?>` handles in `BotManager` and cancelling them immediately on phase changes or table teardown.
- **JWT Identity Alignment:** `TokenValidationService` extracts the `username` claim directly from the JWT so `SessionManager` and `PokerGameEngine` share identical routing keys.
- **UI Thread Violations:** Enforced strict main-thread marshalling (`UnityMainThreadDispatcher` / `Platform.runLater`) for all incoming WebSocket events.

---

## Design Patterns

- **Actor Model:** `TableActor` mailbox confinement per table.
- **Command Pattern:** `PlayerCommand` (`FoldCommand`, `CallCommand`, `RaiseCommand`, etc.) for uniform action validation and execution.
- **Observer / Pub-Sub:** `IGameEventListener` on the server (`NetworkEventAdapter`, `BotManager`) and `EventBus` on the client.
- **Repository Pattern:** `IPlayerRepository` decoupling business logic from SQL/HikariCP.
- **State Machine:** `GameState` enum governing legal phase transitions.

---

## Testing Strategy

- **Engine Unit Tests:** `PokerGameEngine` is decoupled from WebSockets, allowing JUnit tests to inject `PlayerCommand` objects directly and assert pot math, stack deductions, and state transitions.
- **HandRanker Verification:** Exhaustive unit tests covering all hand rankings, tie-breakers, and kicker resolution.
- **In-Memory Repository Mocks:** `ServerAuthService` and JWT flows can be tested against an in-memory `IPlayerRepository` without requiring a running MySQL instance.

---

## Roadmap

- [ ] **Complete Unity Client UI & Animations:** Replace prototype text cards with 2D card sprites and `DOTween` chip/card animations.
- [ ] **Multi-Way Side Pots:** Expand `BettingPot` for complex multi-player all-in scenarios.
- [ ] **Asynchronous Persistence:** Move database writes off the `TableActor` thread onto a non-blocking write-behind worker queue.
- [ ] **Graceful Reconnection Window:** Grant disconnected players a 60-second grace period to reclaim their seat before auto-folding.
- [ ] **Horizontal Scaling:** Introduce a Redis Pub/Sub backplane for distributed game server nodes.