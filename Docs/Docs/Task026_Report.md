# Task 026 — Слоты и конкуренция

**Статус: PASS.** Очередь, конкуренция за слоты, логическое перемещение мебели и восстановление нового approach point проверены.

## Реализация

- Команда, упёршаяся в занятый слот, остаётся в очереди; ожидание измеряется игровыми тиками и ограничено текущим `ActionService.ApproachTimeoutTicks`. По истечении deadline команда пропускается с `QueueSkipReason.SlotOccupied`, после чего очередь продолжает обработку.
- Автономная команда при первом конфликте один раз запрашивает альтернативу через существующий `AutonomousActionChooser`. Новая цель валидируется до замены; если её слот занят, команда сохраняется до освобождения ресурса или timeout.
- `SlotWaitStartedAtTick` сохраняется в queue snapshot. Старые JSON без этого поля загружаются со значением `0`.
- `FurnitureMoveService` атомарно заменяет `FurniturePlacement` и `WorldObject.ApproachPosition`; placement и replacement связаны со стабильным `InstanceId`, поэтому нельзя переместить другой экземпляр того же определения.
- Перемещение отклоняется при активном или визуально удерживаемом reservation любого слота экземпляра. Geometry rejection и reservation refusal не меняют layout или registry.
- Queue не резервирует будущее действие: stable `TargetId` остаётся в очереди; повторная проверка запускает его к новой approach point. Snapshot registry сохраняет новую позицию и неизменные slot IDs.

## Acceptance и проверка

| Критерий | Результат | Проверка |
|---|---|---|
| A01: два NPC, один занятый слот, второй выбирает доступную альтернативу | PASS | `ActionQueueTests.AutonomousQueue_ReplansToAnAvailableAlternativeAfterSlotConflict` |
| Три актёра на двух местах и стабильная конкуренция по ID | PASS | `ThreeActors_UseTwoSlotsWithoutBlockingEachOther`, `SlotConflictPriority_IsStableByActorIdAndNotQueueSource` |
| Ожидание занятого слота ограничено, затем очередь продолжает работу | PASS | `OccupiedSlotWait_ExpiresAtApproachTimeoutAndContinuesQueue`, `QueueSnapshot_PreservesOccupiedSlotWaitDeadline` |
| Устаревшая цель пропускается без исключения | PASS | `StaleTarget_IsRecheckedBeforeStartAndSkippedWithReason` |
| Wait deadline переживает save/load; legacy JSON загружается | PASS | `SaveLoad_PreservesQueuedSlotWaitDeadline`, `QueueSnapshot_LegacyWithoutSlotWaitStartedAtTickLoadsAsNotWaiting` |
| Активное и visual-exit reservation блокируют перенос без частичной мутации | PASS | `FurnitureMoveTests.TryMove_RejectsActiveReservationWithoutChangingPlacementOrApproachPoint`, `TryMove_RejectsVisualExitReservationUntilItIsReleased` |
| Queued intent сохраняет ID и стартует по новой approach point | PASS | `FurnitureMoveTests.TryMove_PreservesQueuedIntentAndStartsItAtTheNewApproachPoint` |
| Instance identity, geometry rejection and reservation/registry snapshots after move | PASS | `TryMove_DoesNotMoveAnotherInstanceOfTheSameDefinition`, `TryMove_RejectsOverlappingPlacementWithoutChangingWorldState`, `TryMove_PersistsUpdatedApproachPointInRegistrySnapshot`, `TryMove_PreservesOtherActiveReservationsAcrossRegistryAndActionSnapshots` |

## Изменённые файлы

- `Assets/_Project/Runtime/Gameplay/Actions/ActionQueueService.cs`
- `Assets/_Project/Runtime/Gameplay/Actions/ActionService.cs`
- `Assets/_Project/Runtime/Gameplay/Actions/QueuedAction.cs`
- `Assets/_Project/Runtime/Gameplay/Housing/FurnitureMoveService.cs`
- `Assets/_Project/Runtime/Gameplay/Housing/RoomFurnitureLayout.cs`
- `Assets/_Project/Runtime/Gameplay/Housing/FurniturePlacement.cs`
- `Assets/_Project/Runtime/Gameplay/World/WorldObjectRegistry.cs`
- `Assets/_Project/Tests/EditMode/ActionQueueTests.cs`
- `Assets/_Project/Tests/EditMode/FurnitureMoveTests.cs`
- `Assets/_Project/Tests/PlayMode/InteractionPrototypePlayTests.cs`
- `Assets/_Project/Tests/EditMode/SavePersistenceTests.cs`
- `Docs/Tasks.md`; `Docs/Docs/ACTION_SYSTEM.md`, `INTERACTIONS.md`, `SIMULATION.md`, `SAVE_PERSISTENCE.md`, `IMPLEMENTATION_STATUS.md`, `TESTING.md`, `PROJECT_STATUS.md`, `Task026_Report.md`, `Task029_Report.md`

## Verification

- Unity EditMode: **PASS, 736/736** (0 failed, skipped or inconclusive); `FurnitureMoveTests` 7/7.
- Отдельный legacy JSON regression test: **PASS, 1/1**.
- Final PlayMode full run after Housing changes: **121/127**; шесть failures остались в UI shell/queue input interaction; `Sleep_CancelledMidwayKeepsOnlyReceivedEnergy` targeted **PASS, 1/1** после ожидания завершения visual exit.
- Standalone build и ручная visual move-check: **NOT RUN**; scene-transform/UI Build & Buy integration не входит в логический контракт.

## Прочитанные документы и разделы

- `Docs/README.md` и `Docs/Docs/DOCUMENT_INDEX.md` — полностью; `Docs/AGENTS.md` — инструкции документации.
- `Docs/Tasks.md` — Task 026 и следующая Gate Task 030; `Docs/Docs/INTERACTIONS.md` — слоты, конкуренция и acceptance; `GAMEPLAY_RULES.md` — GR-03; `QA_PLAYTEST.md` — §2, A01.
- `ACTION_SYSTEM.md` — объекты/слоты, lifecycle, очередь и snapshots; `SIMULATION.md` — §2–4; `IMPLEMENTATION_STATUS.md`, `TESTING.md` и `PROJECT_STATUS.md` — текущие статусы.

## Следующий шаг

Task 026 завершена в указанном логическом scope. По актуальной очереди в `Docs/Tasks.md` сначала нужно пройти Gate 021; Task 030 начнётся после его PASS и требует 7 дней визуального и 30 дней headless прогона с 3–6 NPC. Проверка 030 остаётся NOT RUN; для визуальной части нужен доступный live Editor. `RoomFurnitureLayout` не входит в `GameSession` snapshot; проверены roundtrip logical approach point и active slots через `WorldObjectRegistry`/`ActionService` snapshots.