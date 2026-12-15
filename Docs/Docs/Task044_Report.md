# Task 044 — Отношения

**Статус: PASS по acceptance Task 044; broader relationship system remains partial.** По owner decision D38 реализовано минимальное directed relationship state; факт-производные статусы и договоры не добавлялись.

## Контракт и реализация

- `GameSession.Relationships` владеет состоянием relationships. `RelationshipEdge(A,B)` не симметричен: отсутствие edge — незнакомство, существующий edge с нулевыми метриками — знакомство/нейтральное отношение.
- Edge хранит liking `-100..100`, trust/respect/romantic interest/tension `0..100`, `LastContactTick`, `LastInteractionId` и repeat counter. Числовая familiarity не вводилась: её факт знакомства кодирует само наличие edge.
- `RelationshipService.ApplyInteraction` применяет typed `RelationshipChange`, ограничивает метрики после каждого изменения и отвергает self-edge, неизвестных actor IDs и движение времени назад.
- D38: тот же interaction, повторённый в течение 60 игровых тиков, получает последовательный half-life по integer delta: `1`, `1/2`, `1/4` …; после более чем 60 тиков серия сбрасывается. Agreements остаются отдельным владельцем.
- Relationship snapshot включён в `GameSessionSnapshot`; schema поднята с v2 до v3. Migration 2→3 добавляет пустой relationship state для старых сохранений.
- По owner decision fact-derived neighbor/colleague/friend statuses отложены до causal event graph Task 047. Социальные actions не интегрировались: они относятся к Task 045.

## Проверки

| Критерий | Результат | Evidence |
|---|---|---|
| S01: A→B отличается от B→A; unknown отличается от neutral | PASS | `EdgesAreDirectedAndAnExistingNeutralEdgeDiffersFromUnknown` |
| Repeat compliment быстро теряет эффект и сбрасывается вне окна | PASS | `RepeatedComplimentWithinOneHourHalvesItsEffectAndWaitBeyondWindowResetsIt`: 16 → 8 → 4, после окна снова 16 |
| Метрики bounded и game time monotonic | PASS | `MetricsClampToTheirDefinedRangesAndTimeCannotMoveBackwards`, включая крайние `int` deltas |
| Snapshot восстанавливает repeat state и отвергает будущие edges атомарно | PASS | `SnapshotRestorePreservesRepeatStateAndRejectsFutureEdgesAtomically` |
| Save/load preserves direction and repeat counter | PASS | `SaveLoad_PreservesDirectedRelationshipAndRepeatCounter` |
| Legacy schema migration | PASS | `SchemaTwoMigration_AddsAnEmptyRelationshipSnapshotForLegacySaves`; migration fixture chain 0→1→2→3 |
| Компиляция и тесты | PASS | `unity recompile`: no diagnostics; focused `RelationshipServiceTests` 4/4; `SavePersistenceTests` 18/18; full EditMode 612/612 |
| Console | PASS | `console get --since 425 --level error`: 0 new entries; ground truth `compilationFailed=false`, `consoleErrors=0` |

## Ограничения

- Фактовые статусы намеренно не хранятся и не выводятся до Task 047 (D38); их источником должен стать causal event graph, не новый параллельный facts module.
- `Agreement` и социальное действие/ActionService integration остаются вне Task 044; downstream work — Tasks 045/047.
- Save schema 3 backward compatibility проверена через v2→v3 migration; Player/IL2CPP build не запускался.

## Изменённые файлы

- `Assets/_Project/Runtime/Gameplay/Relationships/RelationshipService.cs`.
- `Assets/_Project/Runtime/Application/Session/GameSession.cs`, `GameSessionSnapshot.cs`.
- `Assets/_Project/Runtime/Infrastructure/Persistence/SaveMigrationRunner.cs`.
- `Assets/_Project/Tests/EditMode/RelationshipServiceTests.cs`, `SavePersistenceTests.cs`.
- `Docs/Tasks.md`; `Docs/Docs/DECISIONS.md` (D38), `SIMULATION.md`, `SAVE_PERSISTENCE.md`, `CHARACTER_SOCIAL.md`, `TESTING.md`, `IMPLEMENTATION_STATUS.md`, `PROJECT_STATUS.md`, `DOCUMENT_INDEX.md`, этот отчёт.

## Документы и разделы, прочитанные для задачи

- `Docs/README.md`, `Docs/Docs/DOCUMENT_INDEX.md`, `Docs/Tasks.md` — Task 044, зависимости и ближайшие задачи.
- `Docs/Docs/GDD.md` — §6.1; `Docs/Docs/CHARACTER_SOCIAL.md` — §§3–5; `Docs/Docs/GAMEPLAY_RULES.md` — GR-07.
- `Docs/Docs/SIMULATION.md` — §5; `Docs/Docs/SAVE_PERSISTENCE.md` — §7; `Docs/Docs/PROJECT_STRUCTURE.md` — §0.
- `Docs/Docs/ARCHITECTURE.md` — зависимости Gameplay/Application; `TESTING.md`, `IMPLEMENTATION_STATUS.md`, `PROJECT_STATUS.md`, `DECISIONS.md` — процедуры, статусы и D38.

## Следующая задача

Task 045 зависит от незавершённой Task 026 и остаётся заблокированной. Task 046 зависит от 044 и является следующим незаблокированным пунктом по списку; его фактовые статусы остаются отделены от D38-дефerral до Task 047.