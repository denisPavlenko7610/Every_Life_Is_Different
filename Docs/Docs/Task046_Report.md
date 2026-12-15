# Task 046 — Знания, память, приватность

**Статус: PARTIAL.** Базовые WorldFact/Knowledge/Memory state и приватность реализованы, но acceptance «NPC не выбирает неизвестную вакансию» остаётся `NOT RUN` по D39 до появления vacancy candidates в Task 040. Task 046 не закрывается.

## Контракт и реализация

- `GameSession` owns `WorldFactRegistry`, `KnowledgeService` и `MemoryService`; они используют зарегистрированные actor IDs и игровой tick, без `MonoBehaviour`, Unity references, статических singleton или frame-time зависимостей.
- `WorldFact` immutable: stable ID, type, payload ID, event tick, participants, visibility и shareability. Fact registration rejects duplicate IDs, invalid actors and malformed participants; snapshots sort facts by ID.
- `KnowledgeEntry` хранится отдельно на actor/fact и содержит источник, source actor, learned tick, reliability `0..100` и разрешённые каналы. `TryGet`/`Knows` возвращают false для неизвестного факта («не знаю»).
- Реализованы channels: participation (только participant), observation (только public facts), direct message, conversation (только если источник знает факт и имеет соответствующий shareability flag) и public news (только public facts с `PublicNews` permission).
- `MemoryEntry` требует, чтобы actor знал fact. Importance `0..100`, `decayPerTick >= 0`; текущая importance вычисляется детерминированно по игровым тикам. Повторный remember обновляет entry; snapshots сохраняют исходную importance и decay parameters.
- Schema поднята до v4: facts/knowledge/memory включены в `GameSessionSnapshot`; migration 3→4 создаёт пустые коллекции legacy saves, migrations 0→1→2→3→4 проходят fixture chain.

## Проверки

| Критерий | Результат | Evidence |
|---|---|---|
| S02: приватный разговор не доходит до третьего | PASS | `PrivateConversationIsKnownOnlyByParticipantsAndCannotBeShared`: participation для A/B, observation/news/share/C — отказ, C не получает entry |
| Knowledge channels и происхождение | PASS | `ObservationDirectMessageConversationAndPublicNewsUseTheirAllowedChannels` проверяет observation, direct message, conversation, public news и actor/source fields |
| Memory importance decay | PASS | `MemoryImportanceDecaysByGameTicksAndCannotBeCreatedForUnknownFacts`: 20 → 5 → 0 по ticks; неизвестный fact не создаёт memory |
| Snapshot integrity | PASS | Fact/knowledge snapshots проверены roundtrip и restore; памяти соответствует actor/fact knowledge entry |
| Save/load compatibility | PASS | `SaveLoad_PreservesPrivateKnowledgeAndMemoryState`; schema v2→v4 и v3→v4 legacy migrations |
| Компиляция и тесты | PASS | `unity recompile`: `up_to_date`, 0 errors/warnings; focused `KnowledgeServiceTests` 3/3, `SavePersistenceTests` 20/20; full EditMode 617/617 |
| Console | PASS | `console get --since 539 --level error`: 0 new entries; ground truth `compilationFailed=false`, `consoleErrors=0` |

## Оставшийся acceptance и границы

- NPC unknown-vacancy selection — `NOT RUN`: career/vacancy candidate model отсутствует, а владелец согласовал отложить этот критерий до Task 040 (D39). Не создано фиктивного vacancy/job subsystem и не добавлена выборочная заглушка в AI.
- Causal `causeIds`/event sequence, public chronicle and relationship status projections не реализованы здесь; их источник и acceptance относятся к Task 047.
- Standalone/IL2CPP build и PlayMode не запускались: state transitions проверены pure Gameplay EditMode tests.

## Изменённые файлы

- `Assets/_Project/Runtime/Gameplay/Knowledge/WorldFactRegistry.cs`, `KnowledgeService.cs`, `MemoryService.cs`.
- `Assets/_Project/Runtime/Application/Session/GameSession.cs`, `GameSessionSnapshot.cs`; `Assets/_Project/Runtime/Infrastructure/Persistence/SaveMigrationRunner.cs`.
- `Assets/_Project/Tests/EditMode/KnowledgeServiceTests.cs`, `SavePersistenceTests.cs`.
- `Docs/Tasks.md`; `Docs/Docs/DECISIONS.md` (D39), `SIMULATION.md`, `SAVE_PERSISTENCE.md`, `CHARACTER_SOCIAL.md`, `TESTING.md`, `IMPLEMENTATION_STATUS.md`, `PROJECT_STATUS.md`, `DOCUMENT_INDEX.md`, этот отчёт.

## Документы и разделы, прочитанные для задачи

- `Docs/README.md`, `Docs/Docs/DOCUMENT_INDEX.md`, `Docs/Tasks.md` — Task 046, Task 040 и Task 047.
- `Docs/Docs/SIMULATION.md` — §5; `Docs/Docs/CHARACTER_SOCIAL.md` — §§5–6; `Docs/Docs/GAMEPLAY_RULES.md` — GR-06.
- `Docs/Docs/SAVE_PERSISTENCE.md` — §7; `Docs/Docs/PROJECT_STRUCTURE.md` — §0; `Docs/Docs/TESTING.md`, `IMPLEMENTATION_STATUS.md`, `PROJECT_STATUS.md`, `DECISIONS.md` — project procedures/status.

## Следующая задача

Task 045 remains blocked by Task 026; Task 047 remains blocked until Task 046 is complete. Next, inspect the queue for an independent, unblocked task; do not close Task 046 before Task 040 verifies vacancy selection.