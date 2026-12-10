# Task 026 — Слоты и конкуренция

**Статус: PARTIAL.** Проверяемая часть очереди и сохранения реализована и проверена; Task 026 остаётся открытой до решения контракта перемещения мебели.

## Реализация

- Команда, упёршаяся в занятый слот, остаётся в очереди; ожидание измеряется игровыми тиками и ограничено текущим `ActionService.ApproachTimeoutTicks`. По истечении deadline команда пропускается с `QueueSkipReason.SlotOccupied`, после чего очередь продолжает обработку.
- Автономная команда при первом конфликте один раз запрашивает альтернативу через существующий `AutonomousActionChooser`. Новая цель валидируется до замены; если её слот занят, команда сохраняется до освобождения ресурса или timeout.
- `SlotWaitStartedAtTick` сохраняется в queue snapshot. Старые JSON без этого поля загружаются со значением `0`.
- Для перемещения мебели новый API и политика резерва не вводились: владелец выбрал оставить критерий блокером, чтобы не угадывать поведение активного или ожидающего действия.

## Acceptance и проверка

| Критерий | Результат | Проверка |
|---|---|---|
| A01: два NPC, один занятый слот, второй выбирает доступную альтернативу | PASS | `ActionQueueTests.AutonomousQueue_ReplansToAnAvailableAlternativeAfterSlotConflict` |
| Три актёра на двух местах и стабильная конкуренция по ID | PASS | `ThreeActors_UseTwoSlotsWithoutBlockingEachOther`, `SlotConflictPriority_IsStableByActorIdAndNotQueueSource` |
| Ожидание занятого слота ограничено, затем очередь продолжает работу | PASS | `OccupiedSlotWait_ExpiresAtApproachTimeoutAndContinuesQueue`, `QueueSnapshot_PreservesOccupiedSlotWaitDeadline` |
| Устаревшая цель пропускается без исключения | PASS | `StaleTarget_IsRecheckedBeforeStartAndSkippedWithReason` |
| Wait deadline переживает save/load; legacy JSON загружается | PASS | `SaveLoad_PreservesQueuedSlotWaitDeadline`, `QueueSnapshot_LegacyWithoutSlotWaitStartedAtTickLoadsAsNotWaiting` |
| Перемещение мебели согласовано с активными и ожидающими резервами | BLOCKED / NOT RUN | `WorldObjectRegistry` не имеет операции перемещения, `RoomFurnitureLayout` не обновляет существующий placement; move policy не задана |

## Изменённые файлы

- `Assets/_Project/Runtime/Gameplay/Actions/ActionQueueService.cs`
- `Assets/_Project/Runtime/Gameplay/Actions/ActionService.cs`
- `Assets/_Project/Runtime/Gameplay/Actions/QueuedAction.cs`
- `Assets/_Project/Tests/EditMode/ActionQueueTests.cs`
- `Assets/_Project/Tests/EditMode/SavePersistenceTests.cs`
- `Docs/Docs/ACTION_SYSTEM.md`, `SIMULATION.md`, `SAVE_PERSISTENCE.md`, `IMPLEMENTATION_STATUS.md`, `TESTING.md`, `PROJECT_STATUS.md`, `DOCUMENT_INDEX.md`

## Verification

- Unity Editor EditMode: **PASS, 591/591** (0 failed, skipped or inconclusive); финальный `test status` завершился за 5.64 с.
- Отдельный legacy JSON regression test: **PASS, 1/1**.
- Editor Console после прогона: **PASS**, `compilationFailed=false`, `compiling=false`, `consoleErrors=0`, новых записей нет; 20 текущих warnings остаются.
- Отдельный `unity recompile`: **NOT RUN**; компиляция подтверждена завершившимся EditMode run.
- PlayMode, standalone build и ручной visual move-check: **NOT RUN**; move-check заблокирован отсутствием контракта.

## Прочитанные документы и разделы

- `Docs/README.md` и `Docs/Docs/DOCUMENT_INDEX.md` — полностью; `Docs/AGENTS.md` — инструкции документации.
- `Docs/Tasks.md` — Task 025–027; план не редактировался и Task 026 не удалялась.
- `Docs/Docs/INTERACTIONS.md` — слоты и конкуренция; `GAMEPLAY_RULES.md` — GR-03; `QA_PLAYTEST.md` — §2, A01.
- `ACTION_SYSTEM.md` — единственный путь исполнения, объекты/слоты, lifecycle, очередь/автономия и snapshots; `SIMULATION.md` — §2; `SAVE_PERSISTENCE.md` — состав и восстановление snapshot.
- `IMPLEMENTATION_STATUS.md`, `TESTING.md` и `PROJECT_STATUS.md` — фактический статус, тестовые подтверждения и блокеры.

## Следующий шаг

Получить решение владельца об операции перемещения существующей мебели и политике для активного/ожидающего резерва; после этого завершить оставшийся acceptance Task 026. Task 025 остаётся независимо заблокированной своим unresolved scope.