# Фактическая готовность систем

Обновлено 10.12.2026 (Task 023 A02/T01 и Task 024 acceptance проверены; Task 026 частично проверена: полный EditMode 591/591, перемещение мебели не поддержано). Статусы: `NotStarted`, `Partial`, `Implemented`, `Verified` (реализовано и проверено тестами, указанными в столбце «Подтверждение»). GDD и FUNCTIONAL_SPEC описывают целевую игру, не готовность. Журнал проверок — [PROJECT_STATUS](PROJECT_STATUS.md).

| Система | Статус | Подтверждение | Что осталось |
|---|---|---|---|
| Слои и сборки (Gameplay/Application/Infrastructure/Presentation/Bootstrap) | Verified | `ArchitectureTests` (6), `unity recompile` без ошибок | — |
| Часы, календарь, скорость, пауза | Verified | `GameClockTests`, `SimulationStepperTests` | политика лимита Demo (T03: границы и лимит на уровне шага проверены), потребители флагов часа/дня |
| Единый ход мира (`SimulationRunner`/`SimulationTicker`) | Verified | `SimulationStepperTests`, `GameSessionTests` (закрытый runner не продвигается), PlayMode `SessionLifecyclePlayTests` | — |
| Жизненный цикл сессии (новая игра → загрузка → меню → новая игра) | Verified | `GameSessionTests`, `SavePersistenceTests` (8), PlayMode `SessionLifecyclePlayTests` | нет корневого Application-scope (каждая сцена строит свой scope и свою `GameSession`; решение владельца), нет UI сохранения/загрузки и передачи новой сессии из GameFlow, нет UI возврата в меню |
| Персонажи (`CharacterRegistry`) | Verified | `InteractionCoreTests`, `SimulationStepperTests`, `ActionQueueTests` | визуальные представления нескольких персонажей (сцена прототипа показывает одного), удаление персонажа |
| Потребности | Verified | `NeedsTests`, `ActionEffectsTests` | подключение всех потребностей к действиям (только бытовые) |
| Действия: lifecycle, резервы, execution id, замена | Verified (Task 023: A02/T01) | Unity EditMode 83/83, PlayMode 16/16; `unity recompile` без ошибок | освободить слот после визуального выхода из позы (A07, T22) |
| Объекты мира: определение → экземпляр → слоты (A07, T19) | Verified | `WorldObjectTests` (13), PlayMode `WorldObjectsPlayTests` (3) | автоудаление при уничтожении `GameObject`, перемещение и покупка мебели (Build & Buy), экземпляры без слота |
| Эффекты действий внутри lifecycle | Verified | `ActionEffectsTests`, `InteractionCoreTests` | эффекты кроме потребностей и комфорта |
| Очередь и Utility AI v1 | Verified (Task 024); Partial (Task 026: конкуренция слотов) | Полный Unity EditMode 591/591; `ActionQueueTests`, `SavePersistenceTests`, включая ожидание занятого слота и сохранение wait tick | Перемещение мебели не интегрировано с `WorldObjectRegistry`; согласование активного резерва при move остаётся блокером; NPC roster/weights не заданы в prototype-сцене; нет queue/debugger UI |
| Экономика: `Ledger`, атомарные операции, повтор по id | Verified | `LedgerTests` | списание цены действия не подключено |
| Кухня: запасы и приготовление/потребление через actions | Partial | `KitchenTests`, `NpcUtilityPlannerTests` (food chain + save/cancel) | холодильник прототипа получает стартовый запас, меню проверяет `take_food` через исполнитель; UI покупки, выбора рецепта и еды и ручная визуальная приёмка остаются открыты |
| Каталог GameData → определения | Partial | `GameDataDefinitionTests`, `GameDataValidatorTests`, `CsvTableTests` (4; адаптер на `RD.Csv`) | остальные каталоги (Careers, Skills, ...) не импортируются; статусы `asset_status`/`integration_status` не гейтят |
| Политика статусов контента (A14, T18, T27) | Verified | `ContentAvailabilityTests`, `KitchenTests`, `ActionAvailabilityTests`, `WorldObjectsPlayTests`, реальный GameData import test Task 024 | пять actions и два recipes включены; остальные определения остаются draft/unverified; покупка еды не гейтится статусом |
| Локализация (`TextService`, 13 локалей) | Partial | `LocalizationTests`, PlayMode `SessionLifecyclePlayTests` (меню берёт текст из `TextService` во всех 13 локалях, язык сохраняется между сценами через `LanguagePreference`) | plural/fallback покрыты частично; выбор языка в меню отсутствует |
| Целостность сцен, префабов и ассетов (T26) | Verified | `AssetIntegrityTests` | сброс authoring-полей без битой ссылки, `SerializeReference` (не используется), ассеты вне `Assets/_Project` |
| Контролируемый персонаж (`GameSession.ControlledActorId`, `TryControl`, T20) | Verified | `GameSessionTests` (`Control_*`, `World_*`), PlayMode `SharedHudPlayTests` | UI выбора персонажа (портреты, горячие клавиши), камера следует за выбранным, второй `InteractionController` на сцене |
| HUD и контекстное меню | Partial | PlayMode `LiveHudPlayTests`, `ContextMenuPlayTests`, `SharedHudPlayTests` | HUD читает только управляемого (потребности, счёт, статус действия); остальные персонажи в HUD не показываются |
| Анимации действий (`CharacterClipPlayer`, Humanoid-клипы) | Partial | EditMode `HouseholdAnimationAssetsTests`, PlayMode `CharacterClipPlayerPlayTests`, `Sit_PosesOnSofaThenReturns` | клипов еды, душа, готовки, чтения, работы нет (MISSING); цикл лежания — удержание кадра; женский персонаж в позах и ×10 визуально не проверены |
| Навигация (`CharacterMover`) | Verified (отказы) / Partial (пауза) | `CharacterMoverPlayTests`, `NavigationFailurePlayTests`, PlayMode прототипа | пауза останавливает подход и визуальный переход; удержание слота до конца визуального выхода остаётся открытым (T22) |
| Главное меню и GameFlow | Partial | PlayMode `SessionLifecyclePlayTests`: `SceneNavigator` ждёт `isDone`, отвергает второй запуск; меню отображает тексты `TextService` | UIDocument меню получил `MenuScreen.uxml` (раньше `sourceAsset` был пуст и `MenuView` падал при старте); пауза/возврат в меню из игры, подтверждения выхода нет |
| Сохранения v1 | Verified | Task 020; `SavePersistenceTests` (13), Task024 NPC stream/weights/decision breakdown и active cooking roundtrip | нет UI слотов/автосохранения; полный набор независимых RNG-потоков — Task 031; standalone/IL2CPP NOT RUN |
| Редакции Demo/Full | NotStarted | `ActionService` принимает `GameEdition`, сцена использует `Full` | профили сборок, лимит Demo |
| Миграция сцен и ассетов (T26) | Partial | PlayMode загружает сцену; `Action_*.asset` и сцена читаются без Missing Script | в сцене остаются устаревшие serialized-поля (`_accountId` HUD, `_durationTicks` в ассетах действий) до пересохранения в Editor |

## Известные риски

- Поля `_durationTicks`, `_approachTimeoutTicks` в `Action_*.asset` и `_accountId` в сцене больше не читаются кодом; Unity удалит их при следующем сохранении. Длительность действия берётся из каталога GameData.
- Идентичность прототипа (`actor.a`, `account.actor.a`) задаётся сериализованными полями `InteractionPrototypeScope` и попадает в `GameSessionSettings`; контроллер и HUD читают её из `GameSession`. Сериализованные `_actorId` в сцене устарели и исчезнут при пересохранении.
