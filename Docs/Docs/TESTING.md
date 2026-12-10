# Тестирование

Обновлено 10.12.2026 (Task 023 A02/T01 PASS; Task 024 PASS; Task 026 частично проверена: полный EditMode 591/591, перемещение мебели заблокировано отсутствием move-контракта). Проверкой считается только то, что реально запускалось; остальное — `NOT RUN`.

## Команды

Редактор проекта должен быть открыт (`unity status` показывает `ready`); если Editor занят импортом, подождать.

```powershell
unity recompile
```

```powershell
unity command test run --mode editor --async-tests true
```

```powershell
unity command test run --mode playmode --async-tests true
```

```powershell
unity command test status
```

```powershell
unity command console status
```

`test status` повторять до `status: completed`; в сводке — `total/passed/failed`, список упавших тестов и сообщения. Во время прогона не менять `.cs` и ассеты (перекомпиляция прервёт тесты).

## Где что лежит

| Набор | Сборка | Путь | Что проверяет |
|---|---|---|---|
| EditMode | `LifeSim.EditModeTests` | `Assets/_Project/Tests/EditMode` | чистые правила без сцены: часы, потребности, действия, очередь, эффекты, экономика, кухня, каталог, локализация, сессия, persistence, архитектура сборок |
| GameData CSV и asset bindings | `LifeSim.EditModeTests` | `Assets/_Project/Tests/EditMode/CsvTableTests.cs`, `AssetIntegrityTests.cs` | BOM и quoting CSV, multiline-поля, структурные ошибки, необязательные колонки; GUID-ссылки prefab-ов и ассетов |
| PlayMode | `LifeSim.PlayModeTests` | `Assets/_Project/Tests/PlayMode` | сцена `InteractionPrototype`: клик-перемещение, действия, меню, HUD, пауза и скорость; переходы игра → меню → игра (`SessionLifecyclePlayTests`) |

Общие фикстуры: `ActionTestWorld` (каталог, реестр персонажей). Тесты строят маленький мир целиком (реальные `CharacterRegistry`, `ActionService`, `Ledger`), а не моки.

## Соответствие сценариям TASK-000 §15

| ID | Покрытие | Тесты |
|---|---|---|
| T01, T02, T04 | PASS (EditMode) | `SimulationStepperTests`, `GameClockTests` |
| T03 | PASS (EditMode, на уровне шага мира): ни одна логическая минута не пропущена и не повторена при неровных кадрах, паузах и смене скорости; флаги часа/дня однократны и стоят на своих тиках, в том числе при старте на границе и паузе на границе; шаг на тике лимита доставляется один раз, после него шагов нет, продление лимита продолжает без повтора; действие через полночь и на лимите ведёт себя по длительности. НЕ РЕАЛИЗОВАНО: политика лимита Demo (зависит от редакций), потребителей флагов часа/дня нет | `SimulationBoundaryTests` (9, проверено мутациями: лимит, флаг границы, двойной шаг потребностей на границе), `GameClockTests` |
| T05–T08 | PASS (EditMode) | `InteractionCoreTests` (`Service_*`, `Execution_*`) |
| T09 | PASS (EditMode) | `ActionQueueTests` |
| T10, T11 | PASS (EditMode) | `ActionEffectsTests`, `InteractionCoreTests.Service_SubmitStartsAndPublishesStages` |
| T12 | PASS (EditMode) | `ActionEffectsTests` (комфорт) |
| T13 | PASS для персонажей, очереди, счетов | `ActionQueueTests.Enqueue_RejectsUnknownActor…`, `LedgerTests`, `KitchenTests` |
| T14–T17 | PASS (EditMode) | `KitchenTests`, `LedgerTests` |
| T23 | PASS (EditMode + PlayMode): две сессии не делят часы, счета, персонажей, запуски; `Dispose` отменяет запуски и закрывает runner; после возврата в меню старая сессия закрыта, новая чистая | `GameSessionTests`, `SessionLifecyclePlayTests.GameToMenuToGame_StartsAnIndependentSession` |
| T19 | PASS (EditMode + PlayMode): два объекта одного определения имеют независимые слоты, повтор экземпляра или слота диагностируется и ничего не меняет, удаление объекта отменяет только его исполнения | `WorldObjectTests`, `WorldObjectsPlayTests` |
| T18 | PASS (EditMode + PlayMode): черновик, чужой edition, неизвестный обработчик и нулевая длительность не стартуют ни прямым вызовом, ни из очереди, ни из автономии; меню отключает пункт тем же контрактом; кухня не берёт склад под черновой рецепт | `ContentAvailabilityTests`, `KitchenTests.Cook_RefusesDraftRecipesBeforeTouchingTheStock`, `ActionAvailabilityTests`, PlayMode `WorldObjectsPlayTests` |
| T27 | PASS: повторный импорт не меняет и не теряет строки, статусы сохраняются, неактивность черновых строк проверена по реальному каталогу, `GD050`/`GD051` диагностируют статус и обработчик | `ContentAvailabilityTests.RealCatalog_*`, `GameDataValidatorTests` |
| T20 | PASS (EditMode + PlayMode): игрок, второй игрок и два NPC в одной сессии; управлять можно только персонажем с `CharacterControl.Player`, смена публикуется один раз; HUD и статус действия показывают только управляемого, чужие отказы, потребности и тосты их не меняют, при смене персонажа деньги, потребности и статус перерисовываются без ложного тоста; неуправляемый визуальный исполнитель игнорирует клики; выключенные и уничтоженные представления не останавливают мир | `GameSessionTests` (`Control_*`, `World_*`), PlayMode `SharedHudPlayTests` (6; проверено мутацией: без фильтра по актёру падают 2 теста) |
| T26 | PASS (EditMode, статическая проверка текста сериализации): в `Assets/_Project` нет компонентов без скрипта и скриптов без загружаемого класса, нет ссылок по GUID на отсутствующие ассеты (сцены, префабы, ассеты, материалы, контроллеры, UXML/USS), нет локальных `fileID` без объекта в файле; сканеры проверены на синтетических дефектах. НЕ ПОКРЫТО: сброс authoring-полей без битой ссылки (частично ловят PlayMode-тесты сцены), `SerializeReference` (в проекте не используется), запеченный NavMesh (бинарный, ссылок не несёт) | `AssetIntegrityTests` (5) |
| Task 020 | PASS (EditMode): canonical JSON roundtrip, 100 циклов, продолжение действия без повторных эффектов, сохранённый ledger ID, активная готовка/резерв, paused load, повреждённый main → `.bak`, отказ записи/замены, реальный Windows `File.Replace`, несовместимая версия, bounded read, path traversal и миграция v0→v1 | `SavePersistenceTests` (8); полный EditMode 555/555 |
| Task 023 (A02, T01) | PASS: Unity EditMode 83/83 и PlayMode 16/16; общий lifecycle player/autonomy, cleanup резерваций, commit revalidation, snapshots и равные результаты при паузе/×1/×10 | `InteractionCoreTests`, `ActionQueueTests`, `SimulationStepperTests`, `SavePersistenceTests`, `InteractionPrototypePlayTests`, `NavigationFailurePlayTests` |
| Task 024 | PASS (EditMode + PlayMode): shift deadline, доступ/слоты/деньги, близкие seeded candidates, hysteresis, food chain, отмена и JSON save/load recipe run + utility breakdown | `NpcUtilityPlannerTests` (11), `ActionQueueTests`, `GameSessionTests`, `SavePersistenceTests`, `InteractionPrototypePlayTests` (13) |
| Task 026 | PARTIAL: A01 replan, 3 актёра/2 слота, стабильный порядок по ID, bounded wait/timeout, stale target и сохранение wait tick при load проверены; перемещение мебели и согласованность активных резервов — BLOCKED/NOT RUN | Полный EditMode 591/591; `ActionQueueTests` (`AutonomousQueue_ReplansToAnAvailableAlternativeAfterSlotConflict`, `ThreeActors_UseTwoSlotsWithoutBlockingEachOther`, `SlotConflictPriority_IsStableByActorIdAndNotQueueSource`, `StaleTarget_IsRecheckedBeforeStartAndSkippedWithReason`, wait/timeout/snapshot); `SavePersistenceTests` |
| T21 | PASS (PlayMode): цель на другом острове и вне меша отказывается без движения и без ложного `Arrived`, потеря агента или меша на ходу не даёт прибытия, `Resume` вне меша возвращает `false` и обнуляет достижимость; на сцене недостижимая точка подхода даёт `Failed(Unreachable)`, свободный слот и тост, провал возврата на меш логируется, персонаж не «ходит» и следующее действие отказывает | `CharacterMoverPlayTests` (10, синтетический NavMesh из двух островов), `NavigationFailurePlayTests` (3) |
| T22 | PARTIAL: подход ждёт снятия паузы; при выходе из позы на паузе позиция персонажа и положение модели сохраняются, переход продолжается после возобновления. Удержание слота до конца выхода остаётся открытым | `InteractionPrototypePlayTests` (`Paused_ApproachStartsAfterResuming`, `Paused_ExitPoseKeepsRootAndModelInPlace`) |
| T24 | PASS частично: `TextService` (формат, плюрализация, fallback); меню и HUD используют один язык, тексты меню есть во всех 13 локалях | `LocalizationTests`, `SessionLifecyclePlayTests` (`MenuText_…`, `Language_…`) |
| T25 | PASS (EditMode) | `ArchitectureTests` |

## Ручная проверка (NOT RUN, нужен владелец)

Сцена `Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity`: войти в Play, кликом переместить персонажа, запустить и отменить «Сесть», «Спать», «Достать еду», проверить очередь потребностей и HUD, занять кровать вторым персонажем (только тестами), поставить паузу и сменить скорость. Кнопку «Новая жизнь» в главном меню кликом не проверяли (NOT RUN): переход проверен тестами через `SceneNavigator`. Внутриигрового возврата в меню нет.

## Ограничения среды

- Редактор может быть общим с другой сессией: `unity command test status` показывает последний запуск, и чужой запуск подменяет результат. Проверяйте `fullName` в результатах и при расхождении повторяйте запуск.
- Консоль Editor содержит предупреждения сторонних пакетов (CFXR, Dynamic Weather, пакеты Unity); ошибки проекта проверять через `unity command console status` (`groundTruth.consoleErrors`).
- Мышиные клики и визуальная проверка — вручную.
