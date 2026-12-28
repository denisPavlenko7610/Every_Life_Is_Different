# Instructions for coding agents — LifeSim (A Life of Your Own)

This file contains repository-wide instructions and applies to every project folder. `Docs/AGENTS.md` adds documentation-tree-specific rules only; when working under `Docs/`, follow both files. Preserve any pre-existing local changes and report conflicts rather than silently choosing between incompatible requirements.

## Orientation and reading budget

Orient yourself before edits with `Docs/README.md` and `Docs/Docs/DOCUMENT_INDEX.md`; both are small and are read in full. Do not read the large design documents in full by default: locate the document and heading first, then read only that range.

- Find the target with `grep`/`rg` by document title, stable ID (for example `D30`), section heading or the task's "Прочитать" line, then read a bounded range with `offset`/`limit`.
- Read in full only the relevant task sections of `Docs/Tasks.md`, `Docs/Docs/ARCHITECTURE.md` and `Docs/Docs/DECISIONS.md` for architecture changes, and `Docs/Docs/SIMULATION.md` with `Docs/Docs/CONTENT.md` for simulation work.
- `Docs/Docs/GDD.md` (~144 KB), `Docs/Docs/FUNCTIONAL_SPEC.md` (~179 KB) and `Docs/Docs/UI_DESIGN.md` (~97 KB) are read by section only, unless the owner asks for a global review. `Docs/Tasks.md` is the canonical queue and criteria source for TASK, LD and UI; follow its links to the relevant design contracts.
- For art work read the relevant sections of `Docs/Docs/ART_ASSETS.md` and the latest `Docs/Docs/AssetAudit_*.md`.
- Re-read the exact section before editing it; never edit or cite a document you only grepped. The file on disk wins over a summary, memory or an earlier report.

Name the documents and sections actually read in the task report. The package was unpacked one level deeper: for example, package `Docs/GDD.md` maps to `Docs/Docs/GDD.md` here. Task reports under `Docs/Docs/` are evidence, not task queues. Implement only the current explicit task, not the complete design; existing repository conventions and user instructions take precedence over the package.

## Rules
- Use the installed Unity version and existing packages. Never upgrade Unity, change render pipeline, add paid dependencies, enable cloud services or introduce packages without explicit authorization. Inspect manifest and ProjectVersion.txt first. The project runs Unity 7 (`7000.0.0b2`); do not assume a C# feature or API beyond what compiles in the installed Editor.
- Preserve uncommitted work, assets, GUIDs, .meta files and existing scenes. The user may import assets while you work: re-check `git status` before relying on it. No destructive git commands, no replacing README or AGENTS in an existing repository without reconciliation. Never commit secrets, downloaded ZIP files or paid content. Commit only when asked.
- Runtime gameplay must work offline. Simulation is the source of truth; presentation, news and dialogue do not mutate it directly. Keep C# simulation independent from MonoBehaviour/UnityEngine where practical. Explicit stable IDs, injected random streams and game time; no frame-rate-dependent economic/social outcomes. Use integer monetary minor units.
- Keep code small and coherent; avoid generic managers, speculative frameworks, ECS/Jobs, global service locators, broad event buses or reflection unless a demonstrated requirement justifies them. Reuse compatible existing modules when present; do not invent missing modules. Runtime dependency injection uses the linked `RD.DependencyInjection` module; do not add R3 or other DI/reactive libraries without a demonstrated requirement.
- Separate serialized definitions from mutable state. Do not mutate ScriptableObject assets during gameplay. Avoid hard-coded asset paths in gameplay logic. Keep third-party assets separate, record provenance and licenses. Do not fabricate model filenames, animation clips or asset counts.
- User-visible text uses stable localization keys when gameplay UI is implemented. Keep code identifiers in English. Docs/report may be Russian. Maintain accessible UI and optional pause.
- All authored text shown to players in the game—including UI, dialogue, news, notifications, tutorials, prompts, tooltips, accessibility text and content labels—must have complete, reviewed translations for every locale in `GameData/Texts/UIStrings.csv`: `en` (English), `ru` (Russian), `uk` (Ukrainian), `zh_cn` (Simplified Chinese), `es` (Spanish), `pt_br` (Brazilian Portuguese), `de` (German), `fr` (French), `ja` (Japanese), `pl` (Polish), `ko` (Korean), `tr` (Turkish), and `zh_tw` (Traditional Chinese). The owner accepts the translations already present in GameData as final and reviewed (2026-12-07), regardless of legacy `draft_*` metadata; do not schedule another review of that existing corpus based only on those labels. New or changed player-visible text must have complete, reviewed translations in all 13 locales. Do not ship missing translations or silently rely on another locale as fallback.
- Design reference (owner update, 2026-12-22, D40): The Sims 4 is the reference for the interface and character behaviour; inZOI is the reference for light and presentation of the world. The camera is perspective with a narrow field of view (D41). Take structure and UX conventions, recombine them into our own layouts, naming, icons and palette; never copy their art, icons, fonts, logos, sounds or exact screen layouts (see `Docs/Docs/SUPPORT_ASSETS.md`). The 3D art family stays as set in `Docs/Docs/ART_ASSETS.md` unless the owner changes it.
- For editor tooling, make generation idempotent, validate inputs, never silently overwrite hand-edited assets/scenes. Prefer explicit editor menu invocation. Put editor-only APIs in Editor assemblies/folders. Save generated changes only inside approved project directories.
- Test task-specific behaviors; run available Unity EditMode/PlayMode or build checks when possible. If Unity is unavailable, give exact manual steps and mark tests NOT RUN, not passed. Do not invent verification or screenshots.

## Documentation v0.4 (structure and editions)
Map of all documents: `Docs/Docs/DOCUMENT_INDEX.md`. When organizing the project also use `Docs/Docs/PROJECT_STRUCTURE.md`, `CODE_CONVENTIONS.md`, `SCENES_PREFABS.md`, `ASSET_PIPELINE.md` and `GIT_WORKFLOW.md` (same folder). They are proposed baselines; apply them gradually, only inside the current task, and never as a reason for a mass reorganization of existing files (that needs the owner's agreement, a separate commit and preserved GUIDs/.meta).
- Where those documents differ from this file or the real repository, this file and the repository win. Known differences:

| Document says | This repository |
|---|---|
| `Assets/LifeSim/...`, `ThirdParty/` | `Assets/_Project/...`, `Assets/ThirdPartyAssets/` |
| asmdef `LifeSim.Tests.EditMode` / `PlayMode` | `LifeSim.EditModeTests` / `LifeSim.PlayModeTests` |
| XML docs and comments, `CancellationToken` | no comments, `Awaitable` |
| no DI until agreed | `RD.DependencyInjection` (owner decision) |
| `LifeSim.Domain`, `LifeSim.Interaction`, `Features/` | removed; the layer is `LifeSim.Gameplay` (D30); feature = folder inside a layer |

- Demo and Full are built from one Unity project and one codebase (`GAME_EDITIONS.md`, `DEMO_DESIGN.md`, `DEMO_SAVE_TRANSFER.md`, `BUILD_PIPELINE.md`, `STEAM_INTEGRATION.md`, `EDITION_TEST_MATRIX.md`). Do not implement editions, build profiles, Steam integration or demo-save transfer unless the current task says so. Until then: no `if (demo)` or edition define symbols in simulation rules, no global `Resources` catalogs, no static singletons, the game clock, random streams and world state owned by one session that can be disposed and recreated.
- `Docs/Docs/GameData/` (v0.5, start at its `README.md` and `CATALOG_INDEX.md`) holds preliminary CSV catalogs and balance rules: proposals for playtests, not an import-ready or production dataset. Use it only when the current task says so, never import it into Unity or copy its numbers into code on your own.
- Do not create empty modules, folders or asmdefs to match the target structure.
- After each task record the real changes and check results in `Docs/Docs/PROJECT_STATUS.md` and in the chat reply; use `PASS`/`FAIL`/`NOT RUN`. An architectural decision goes to `DECISIONS.md` only after the owner agrees.

## Project layout
The layout follows the sibling game `../Planet_IO` (`Assets/_Project`, layered assemblies, `Tools/`, `UnityTemplates` packages). Layer names come from `Docs/Docs/ARCHITECTURE.md`. Create a folder or asmdef only when a task needs it; never add empty placeholders for future systems.

```
Assets/
  _Project/                     # everything this game owns
    Art/                        # project materials, textures, fonts, variants of third-party assets (originals untouched)
    Editor/                     # editor-only tools, asmdef LifeSim.Editor
    Prefabs/
    Runtime/
      Gameplay/                 # LifeSim.Gameplay: pure C# rules and state, noEngineReferences, no dependencies (D30, replaces Domain)
      Application/              # LifeSim.Application: simulation runner, text service, noEngineReferences; references Gameplay
      Presentation/             # MonoBehaviours, camera, input, animation, UI (asmdef LifeSim.Presentation)
      Infrastructure/           # storage, asset providers, localization
      Bootstrap/                # composition root, the only place that sees concrete implementations
    Scenes/                     # prototype scenes, later production scenes
    Settings/                   # configs, rendering profiles, scene-flow data
    Tests/EditMode, Tests/PlayMode
  ThirdPartyAssets/             # imported packs exactly as downloaded, with their license files; never edited
Docs/                           # design package: README, AGENTS copy, Tasks/, Docs/*.md, asset audits and reports
Tools/                          # PowerShell/Python helpers
```

- Assembly names are `LifeSim.<Layer>`, root namespace `LifeSim.<Layer>`; dependencies point inward (Presentation/Infrastructure -> Application -> Gameplay; Bootstrap references all; Presentation never references Infrastructure; no cycles). `ArchitectureTests` enforces this. Tests live in `LifeSim.EditModeTests` / `LifeSim.PlayModeTests`.
- Put camera, movement and other numeric rules in pure static classes with EditMode tests; keep MonoBehaviours thin (see `Runtime/Presentation/Cameras`).
- Scenes generated by an editor tool contain a marker root object (`__GeneratedByVisualPrototypeBuilder` for the visual prototype) and are rebuilt only after confirmation; scenes without the marker are never overwritten.

## Assets
- Use assets that are already in the project first: `Assets/ThirdPartyAssets/Packs` (3D), `UI`, `Audio` and project variants in `Assets/_Project/Art`. Audit what is really imported (see the latest `Docs/Docs/AssetAudit_*.md`) before asking for anything; never assume a model, clip or texture exists.
- If nothing imported fits, search the internet for candidates, do not pick one silently. Prefer free packs whose licenses permit commercial use (budget for 3D is $0, CC0/permissive preferred, Quaternius family first; see `Docs/Docs/ART_ASSETS.md`), verify the license on the author's page, and give the user 2-4 options, each with name, URL, license, size or model count, and what it would cover.
- Download only the option the user chooses, and say filename, source and size before downloading. Keep the archive outside the repository, import it under `Assets/ThirdPartyAssets/Packs/<Pack>/` with its license file and `.meta` files, never commit archives, then record it in `Docs/Docs/ASSET_REGISTER.csv` and the asset audit. Never download paid content.

## Reusing UnityTemplates
- `../UnityTemplates` (sibling checkout, `MODULES.md`, per-module `README.md`) is the shared library for reusable systems. Before writing any generic system (timers, pause, save, settings, input and rebinding, scene flow, startup, audio, localization, tutorials, state machines, stats, wallet, inventory, quests, interaction, NavMesh movement, cameras, UI helpers) scan `../UnityTemplates/Assets/UnityTemplates/Documentation/ModulesCatalog.md`, read the module README and reuse the module. If a module does not fit, say why in the task report and implement a project-specific version; do not fork it into this repository.
- Connect modules only as local packages: `com.rd.templates.*` `file:` entries in `Packages/manifest.json`, added with `../UnityTemplates/Tools/Templates.ps1 install -Project <game> -Packages <names> -Source Local -Apply`. A fresh checkout needs `UnityTemplates` cloned next to this project.
- Linked files are the UnityTemplates working tree. Never edit them from this project unless the task is explicitly a template change; then say so in the report. Never copy template sources into `Assets/_Project`.
- Reference template assemblies by name from our asmdefs (`RD.Foundation`, ...) and add a template package requirement to the manifest only with authorization. `Packages/manifest.json` lists what is connected today.
- UnityTemplates targets Unity 6000.0 LTS and this project runs Unity 7 (`7000.0.0b2`). Verify that a newly linked unit compiles with zero errors in this Editor before building on it, and report incompatibilities.

## Technology stack
Owner decision, 2026-12-07; it overrides the older package docs where they differ.
- Unity 7 and its current features first: prefer the modern built-in API over legacy or deprecated ones (for example `FindAnyObjectByType`/`FindObjectsByType` without sort mode, URP volume overrides for shadows and exposure, Awaitable, UI Toolkit). When an API is marked obsolete in the Editor, use its replacement.
- UI is UI Toolkit everywhere: UXML + USS + `UIDocument`, localization keys for text, runtime and editor tools alike. No new uGUI/Canvas/TextMeshPro screens, no IMGUI. Pointer-over-UI checks for camera and world input must query UI Toolkit panels, not `EventSystem.IsPointerOverGameObject`.
- Dependency injection uses `RD.DependencyInjection`: each prototype scene owns its `LifetimeScope` in `Runtime/Bootstrap`; use constructor injection and avoid service locators or static service state. The linked module is sourced from the sibling `../RD.DependencyInjection` checkout.

## Code style
- C#: tabs (width 4), Allman braces, `PascalCase` types and members, `_camelCase` private fields, explicit local types instead of `var`, a blank line between logical blocks and before `return`. No code comments or XML docs; express intent through names, constants and validation. Apply to code you add or edit, do not reformat untouched lines.
- Use Unity `Awaitable` for async code, never UniTask and not `Task`; no `FindObjectOfType`/`GameObject.Find` in per-frame methods; name keys, timings and thresholds with constants. Assume Enter Play Mode without domain reload: reset or annotate mutable statics.
- Use the Input System package already installed (`Active Input Handling` is `Input System Package (New)`); do not call `UnityEngine.Input`.

## Task list
- `Docs/Tasks.md` is the only task list until release (numbered, AUD, VIS, BLD, JL, LD and UI tasks): keep new tasks there, not in other docs. Take the task named by the owner, otherwise the next open unblocked one in list order. Read its "Прочитать" line first and work on one task at a time.
- After a task is done and reported in the chat reply (`PROJECT_STATUS.md` updated), continue with the next open unblocked task from `Docs/Tasks.md` unless the owner specified a different task. Skip blocked tasks, unresolved failed Gates, and "Владелец:" decisions that are not yet made; if the next task is ambiguous, stop and ask the owner.
- After recording a completed task's acceptance in `PROJECT_STATUS.md`, either keep its `Tasks.md` card marked complete with its stable ID or remove the card; removal is optional. If removed, retain the stable ID in project history.
- Do not delete a task that has a failed or NOT RUN acceptance item the owner has not accepted; a Gate task is deleted only when it passed.
- Report task results in the chat reply only. Never create report, summary or status files for a task (for example `*_Report.md`, `*_SUMMARY.md`, `TASK_RESULT.md`).

## Working procedure for every task (owner regulation, TASK-000, 2026-12-08)
1. Before starting, read this file and only the relevant docs, code and tests; find the current implementation and reuse its APIs. Do not build a parallel system because you did not look.
2. Decide which layer and which owner holds the state; keep the asmdef direction. State has one owner; views read and send commands.
3. Implement only the requested scope: no unrelated refactors, new dependencies or placeholder classes. On conflicting requirements, state the conflict and take the smallest reversible decision or stop that part.
4. Add or update regression tests for the contract, expected failures and lifecycle (cancel, repeat, stale callback). Run the available checks; never report an unrun check as passed.
5. Update the docs of the changed contract (`ACTION_SYSTEM`, `SIMULATION`, `PROJECT_STRUCTURE`, `IMPLEMENTATION_STATUS`, `TESTING`, `PROJECT_STATUS`) and the roadmap if needed. A significant architectural decision goes to `DECISIONS.md` after the owner agrees; do not change the architecture silently or rewrite the GDD without approval.
6. Final report: what was done, changed paths, compile and test results, manual checks and steps, what stayed unchecked, blockers, decisions, remaining debt and a narrow proposed next task. A CSV row or a class declaration is not a finished mechanic.
Contracts to know before touching them: [ARCHITECTURE](Docs/Docs/ARCHITECTURE.md), [PROJECT_STRUCTURE](Docs/Docs/PROJECT_STRUCTURE.md) §0, [ACTION_SYSTEM](Docs/Docs/ACTION_SYSTEM.md), [SIMULATION](Docs/Docs/SIMULATION.md), [CONTENT_PIPELINE](Docs/Docs/CONTENT_PIPELINE.md), [SAVE_PERSISTENCE](Docs/Docs/SAVE_PERSISTENCE.md) §7, [TESTING](Docs/Docs/TESTING.md), [IMPLEMENTATION_STATUS](Docs/Docs/IMPLEMENTATION_STATUS.md).

## Unity workflow
- Drive the open Editor with the `unity` CLI (skill `unity-cli`: `unity status`, `unity command console status`, `unity command script eval --file ...`, `unity command test run`); do not hand-edit scene or prefab YAML or invent GUIDs. If the Editor is busy importing it reports `unreachable`: wait, do not kill it.
- A task is verified only by what was actually run: compile state, console errors, EditMode/PlayMode results, scene inspection. Everything else is `NOT RUN`.

## Fix what you notice

- While working on code, if you notice something else worth fixing and you are certain the fix is correct, fix it along the way.
  This is an exception to the rules that limit a change to the requested scope.
- If you are not certain, leave the code as is and mention it in the reply.
- Keep the user's uncommitted work intact, and list every extra fix in the reply.

## Your own additions

- When you want to add something that was not asked for, either propose it, or just add it if you are confident the user would agree.
- End the reply with what you added on your own and why.

## Tests are paused

Owner decision, 2026-12-28: the main part of the game is developed first, testing comes later. Until the owner lifts this:

- Do not run tests (EditMode, PlayMode, performance or `Explicit`), even where this file or a task asks for it. Mark them `NOT RUN`.
- Compilation and console checks stay mandatory.
- A non-Gate task whose only `NOT RUN` acceptance items are tests may be closed; either keep its completed card in `Docs/Tasks.md` or remove it, and record those tests as `NOT RUN` in `PROJECT_STATUS.md`. Failed checks, other `NOT RUN` items and Gate tasks follow the usual rules.
- This overrides every other test-running rule in this file, including "Test scope and order" below.

## Test scope and order

- Match the test run to the change. Do not run every test after a small edit. Where this file says tests must pass, it means the
  tests of the scope chosen here.
- Choose the widest scope that any changed file hits:
  - None: documentation and task-list edits only.
  - Module: a change inside one module or feature that keeps its public contract: its own tests (EditMode, plus PlayMode when runtime or
    scene behaviour changed).
  - Dependents: a changed public contract or shared code: that module and every test assembly that depends on it, found through asmdef
    references.
  - Full: shared foundation or bootstrap code, asmdefs, packages, Unity version or project settings, save formats or migrations, mass
    moves or large refactoring, a release or store build, or an owner request.
- Run in priority order and stop at the first failure: compilation and console; tests that cover the changed behaviour; the rest of the
  affected EditMode tests; affected PlayMode tests; then slow, performance, `Explicit` and player-build checks, only when the change
  concerns them or for a release.
- Narrow a run with `unity command test run --filter <name> --filter-type TestName|Assembly|Category` (PlayMode adds
  `--mode playmode --async-tests true`). One filter per run.
- After a fix rerun the failed tests first, then the chosen scope once. Do not rerun a passed scope when nothing it covers has changed.
- When the dependents are unclear, go one scope wider. Report the scope that was run and what was not.
- Gameplay and Application changes usually need only the matching EditMode classes; Presentation changes add the PlayMode tests of the affected screen.
- `ArchitectureTests` belongs to the scope whenever an asmdef or a layer dependency changes.

## Update the task list after a task

- Completion still follows each task's acceptance and Gate rules. An accepted task may remain marked complete with its stable ID or be removed; do not remove unfinished work or a Gate that has not passed.
- A dependency blocks only while its task is listed as open or the current status explicitly records it as incomplete or blocked. A missing task ID is assumed complete for queue selection and does not block by itself; this assumption is not proof that acceptance passed and does not override explicit status evidence.
- Completed or missing IDs may remain in dependency references, tables and `stage-order` comments. Update waiting tasks only when their actual remaining scope or blocker changes; keep partially complete work explicitly listed with what remains.

## Task priority

- Every open task carries one priority: `Critical`, `High`, `Medium` or `Low`. Add it in the same edit that adds a task, right after the
  difficulty label: ``- [ ] `Sonnet / Sol` `High` Task text``.
- `Critical`: broken build or tests, data or save loss, a crash, a security leak or a release blocker. `High`: a broken or missing core
  feature needed for the next release. `Medium`: a normal feature or quality improvement. `Low`: cosmetics, cleanup and ideas.
- Take the highest-priority open, unblocked task with your own difficulty label; list order decides only between equal priorities.
  An unblocked `Critical` task goes first, ahead of the current queue. A task named by the owner still wins.
- Priority never overrides dependencies or gates. When a `Critical` task is blocked, take its open blocker first if your label allows it.
- An older open task without a priority gets one when the queue is next read for work. Existing `P1`, `P2` and `P3` marks mean
  `High`, `Medium` and `Low`.

## Task difficulty labels

- Every open task in `Docs/Tasks.md` carries one label: `Junie Lite / Luna`, `Sonnet / Sol`, `Opus / Astra` or `Владелец`. The table and rules are in that file.
- The name after the slash is the GPT counterpart (Luna, Sol, Astra). Always write the full label.
- Add the label in the same edit that adds a task. When unsure, pick the stronger label.
- `Junie Lite / Luna` (JetBrains Junie, free Lite model): a complete task with named files (up to 5), exact steps, what not to touch and a
  console check. No decisions and no Unity Editor work. Anything less complete is `Sonnet / Sol`.
- `Sonnet / Sol`: a feature that follows an existing pattern, with tests; content with clear criteria. `Opus / Astra`: architecture, saves and migrations,
  simulation, economy and balance, large refactoring, visual design, gates.
- `Владелец`: only what an agent may not do: money, accounts and secrets, the final publish button, inviting live testers. Opus makes every
  other decision, including removing unused files that are in Git, and records it in the task as "Решение:".
- Split mixed tasks: the decision goes to `Opus / Astra`, the mechanical part becomes a `Junie Lite / Luna` task.
- Take the first open, unblocked task with your own label. A label never overrides task order between stages, dependencies or gates.
- Name what a task waits for by ID inside its card, in the line under its heading: `Зависит: 031–034, AUD-35, 101.1, 101.2` Use exact IDs or ranges (list subtasks one by one). The task counter reads only this form
  (dependency tables with an `ID` column work too), so a blocker described only in prose counts as free.
- `Docs/Tasks.md` starts with hidden `<!-- stage-order: ... -->` lines: `Gate 021 = 021 → Gate 030 = 030` means that the next stage waits until every open task of the
  previous one is closed. Update them in the same edit that adds an ID prefix, a stage or a gate, or changes their order.
- After two failed checks, or when the task needs a decision or files it does not name, a weaker model stops, reverts its own edits,
  raises the label by one level and records why. If only a Unity check is left, Junie Lite keeps its edits and sets the label to `Sonnet / Sol`.
- Never present a check without live testers or a real device as feedback from people or a device run.

## Partial types

- Do not use `partial` types. Allow `partial` only when a framework or source generator requires it (for example attributes or Unity/source-generated code); otherwise keep each type in one file.

## No side branches

- Commit directly to `master`. Do not create feature or task branches unless the user asks for one.
- Do not create git worktrees either, unless the user asks for one.
