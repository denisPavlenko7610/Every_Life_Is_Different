# Тестирование

Обновлено 08.12.2026 (TASK-000). Проверкой считается только то, что реально запускалось; остальное — `NOT RUN`.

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
| EditMode | `LifeSim.EditModeTests` | `Assets/_Project/Tests/EditMode` | чистые правила без сцены: часы, потребности, действия, очередь, эффекты, экономика, кухня, каталог, локализация, сессия, архитектура сборок |
| PlayMode | `LifeSim.PlayModeTests` | `Assets/_Project/Tests/PlayMode` | сцена `InteractionPrototype`: клик-перемещение, действия, меню, HUD, пауза и скорость; переходы игра → меню → игра (`SessionLifecyclePlayTests`) |

Общие фикстуры: `ActionTestWorld` (каталог, реестр персонажей). Тесты строят маленький мир целиком (реальные `CharacterRegistry`, `ActionService`, `Ledger`), а не моки.

## Соответствие сценариям TASK-000 §15

| ID | Покрытие | Тесты |
|---|---|---|
| T01, T02, T04 | PASS (EditMode) | `SimulationStepperTests`, `GameClockTests` |
| T03 | NOT COVERED: границы дня и лимит Demo не реализованы | — |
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
| T20, T26 | NOT COVERED: функция не реализована или проверка не написана | — |
| T21, T22 | PlayMode частично (пауза и перемещение в `InteractionPrototypePlayTests`); отказ `Warp` вручную не проверялся | — |
| T24 | PASS частично: `TextService` (формат, плюрализация, fallback); меню и HUD используют один язык, тексты меню есть во всех 13 локалях | `LocalizationTests`, `SessionLifecyclePlayTests` (`MenuText_…`, `Language_…`) |
| T25 | PASS (EditMode) | `ArchitectureTests` |

## Ручная проверка (NOT RUN, нужен владелец)

Сцена `Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity`: войти в Play, кликом переместить персонажа, запустить и отменить «Сесть», «Спать», «Достать еду», проверить очередь потребностей и HUD, занять кровать вторым персонажем (только тестами), поставить паузу и сменить скорость. Кнопку «Новая жизнь» в главном меню кликом не проверяли (NOT RUN): переход проверен тестами через `SceneNavigator`. Внутриигрового возврата в меню нет.

## Ограничения среды

- Редактор может быть общим с другой сессией: `unity command test status` показывает последний запуск, и чужой запуск подменяет результат. Проверяйте `fullName` в результатах и при расхождении повторяйте запуск.
- Консоль Editor содержит предупреждения сторонних пакетов (CFXR, Dynamic Weather, пакеты Unity); ошибки проекта проверять через `unity command console status` (`groundTruth.consoleErrors`).
- Мышиные клики и визуальная проверка — вручную.
