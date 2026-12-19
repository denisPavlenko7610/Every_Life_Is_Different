# CODE_MAP — EveryLifeIsDifferent (LifeSim)

Purpose: index of code and data areas. See `AGENTS.md` and `Docs/AGENTS.md` for working rules.

## Start here
- Task plan: `Docs/Tasks.md`
- Verified status: `Docs/Docs/PROJECT_STATUS.md`
- Documentation index: `Docs/Docs/DOCUMENT_INDEX.md`

## Code (by layer)
- `Assets/_Project/Runtime/Gameplay/` — pure C# rules and state: actions, needs, time, economy, inventory, food, characters and saves.
- `Assets/_Project/Runtime/Application/` — session use cases and services, including simulation, text and save orchestration.
- `Assets/_Project/Runtime/Presentation/` — MonoBehaviours, HUD/UI Toolkit, camera, input and animation adapters.
- `Assets/_Project/Runtime/Infrastructure/` — storage, asset providers and Unity integrations.
- `Assets/_Project/Runtime/Bootstrap/` — composition root and wiring.
- `Assets/_Project/Runtime/Editor/` and `Assets/_Project/Editor/` — editor-only tools.

## Data / assets / tests
- `GameData/` — CSV catalogs and rules; see `Docs/Docs/GameData/README.md` when relevant.
- `Assets/_Project/Tests/EditMode/` and `Assets/_Project/Tests/PlayMode/` — automated tests.
- `Assets/_Project/Scenes/` — scenes.
- `Tools/` — helper scripts.

## Common task -> where to look
- Scope and criteria: `Docs/Tasks.md`; verified status: `Docs/Docs/PROJECT_STATUS.md`.
- Simulation/action/needs/time: `Runtime/Gameplay/*`, then `Runtime/Application/*` and `Tests/EditMode`.
- UI/HUD/input: `Runtime/Presentation/*` and UI Toolkit assets under `Assets/_Project/`.
- Save/load: `Runtime/Gameplay/Saves/*`, `Runtime/Application/*Save*` and `Docs/Docs/SAVE_PERSISTENCE.md`.
- Content/data: `GameData/*`, `Docs/Docs/CONTENT*.md` and relevant validators/importers.

## Verification
- Use Unity CLI/Editor checks per `AGENTS.md`.
- Report compile, console and test results as PASS/FAIL/NOT RUN; never claim unrun checks.

