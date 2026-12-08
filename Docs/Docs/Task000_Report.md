# Отчёт TASK-000: архитектурный фундамент и стабилизация

Дата 08.12.2026. Статус: **ЧАСТИЧНО ВЫПОЛНЕНА**. Сессия (A11, A13, T23), объекты/слоты (A07, без освобождения слота после визуального выхода) и политика статусов контента (A14, T18, T27) сделаны; остались навигационные проверки (T21, T22), несколько управляемых персонажей (T20) и остаток A07, поэтому задачу закрывать нельзя; блок задачи в `TASK_LIST.md` отсутствует, спецификация `Docs/TASK-000_ARCHITECTURE_FOUNDATION.md` остаётся.

## Изменения

- **000.2 Слои.** `LifeSim.Domain` → `LifeSim.Gameplay`; `LifeSim.Interaction` и `Features/` удалены; код разложен по `Gameplay` / `Application` / `Infrastructure` / `Presentation` / `Bootstrap`. Файлы перенесены вместе с `.meta` (GUID сохранены, сцена и ассеты ссылаются по GUID). Namespaces приведены к слоям, `using` отсортированы.
- **000.3 Время (частично).** Единый `SimulationRunner` на сессию продвигается `SimulationTicker` (≤0,25 с реального кадра); `InteractionController` и HUD мир не продвигают (A01). Шаг: потребности всех персонажей → `ActionService` → `ActionQueueService` (A02: очередь в шаге, команды игрока идут через `ReplaceCurrent`/`CancelCurrent`).
- **000.4 Действия.** Один `ActionDefinition` из каталога GameData вместо двух; `ActionDefinitionAsset` хранит только позу, цену и подтверждение (A03). `ExecutionId`, резервы слотов на id исполнения, callback навигации по id, валидация и подготовка до отмены текущего действия (A06). Эффекты исполняются внутри `ActionService`, `ActionEffectsBinder` удалён (A04). `CharacterRegistry` вместо создания состояния при чтении (A05, T13); очередь работает только для зарегистрированных персонажей.
- **000.5 Экономика и кухня.** Покупка: проверки и план до фиксации, повтор по id, нет частичной выдачи (A08). Готовка: резерв ингредиентов, агрегирование повторов, проверка длительности, отмена возвращает резерв, чужой run отклоняется (A09). `OpenAccount` с откатом и статусом `OpenAccountStatus` (A10).
- **000.6 Представление (частично).** `CharacterMover`: `CanReach` не считает неразмещённого агента достижимым (приостановленный агент допустим), `SetPath` и `Warp` проверяются, зависший `Moving` сбрасывается; контроллер логирует отказ возврата на NavMesh (A12). Тождество `actor.a` / `account.actor.a` убрано из HUD-классов: счёт берётся из `CharacterRegistry`.
- **000.7 Сессия и меню (A11, A13).** `GameSession` и `GameSessionSettings` (Application): часы, `Ledger`, `CharacterRegistry`, `ActionService`, очередь и `SimulationRunner` создаются `StartNew` и освобождаются `Dispose` (отмена запусков, закрытие runner: `SimulationRunner.Close`, `IsClosed`). `InteractionPrototypeScope` создаёт сессию и освобождает её в `OnDestroy`; `InteractionController.Construct(GameSession)` и `LiveHudView.Construct(TextService, GameSession)` берут идентичность игрока из сессии, сериализованные `_actorId` удалены. `TextServiceFactory` (Bootstrap) и `LanguagePreference` (Infrastructure, PlayerPrefs) дают одинаковый `TextService` и язык меню и игры. Меню: `MainMenuBootstrap` получает `TextService` из нового `MainMenuScope`, `MainMenuTextProvider` (только en/ru) удалён, `SceneNavigator` (Presentation) ждёт `isDone`, пункт блокируется на время загрузки. В `MainMenu.unity` добавлен объект `MainMenuScope`, а UIDocument получил `MenuScreen.uxml` (раньше `sourceAsset` был пуст, `MenuView` падал при старте).
- **000.7а Объекты мира (A07, T19).** `Gameplay/World`: `WorldObject` (экземпляр: `InstanceId`, `DefinitionId`, слоты) и `WorldObjectRegistry` (регистрация с проверкой формата id, наличия определения в каталоге, повтора экземпляра и слота; `Remove` с событием). `ActionService` принимает реестр и отказывает `UnknownTarget`/`UnknownSlot`, при удалении объекта отменяет его исполнения. `GameSession.Objects`, очередь пропускает элементы удалённых объектов. `InteractionPoint` получил `_definitionId` (в сцене проставлен через Editor: `bed_basic`, `fridge_basic`, `sofa_basic`), `InteractionController.Start` регистрирует точки сцены. Тестовая фикстура `ActionTestWorld.Objects`. Не сделано: освобождение слота после визуального выхода из позы.
- **000.7б Статусы контента (A14, T18, T27).** `ContentStatus` (`Draft`/`Implemented`) в `ActionDefinition` и `RecipeDefinition`; загрузчик читает `implementation_status`: допускается только `implemented`, всё остальное (в т.ч. отсутствие колонки и опечатка) — черновик. Единый контракт: `ActionDefinition.IsPlayableIn` (статус и edition) + `ActionService.IsContentAvailable` (плюс `Minutes > 0` и `ActionEffectParser.IsSupported`); им пользуются `Prepare`, очередь, автономия и меню (`ActionAvailability.Evaluate` получил первым аргументом `isContentAvailable`, причина `error.action_unavailable`, подсказки нет, `ActionMessages.Compose` допускает пустую подсказку). Кухня: `BeginCook` → `CookFailure.Unavailable` для черновика. Валидатор импорта: `GD050` (неизвестный статус, предупреждение), `GD051` (`implemented` без обработчика, ошибка). **Миграция данных:** в `Actions.csv` строки `sleep`, `sit`, `take_food` и в `Recipes.csv` строка `make_salad` переведены в `implemented` (остальные 253 действия и 179 рецептов остались черновиками); ассет `GameDataDefinitions.asset` перегенерирован импортёром (GUID сохранён; обновлены все 1220 строк, потому что прежний ассет хранил устаревшие текстовые колонки `name_*`/`description_*`, которых в CSV v0.5 больше нет, и ничто в коде их не читало). Новые тексты не добавлялись: используется существующий ключ `error.action_unavailable` (13 локалей).
- **000.8 Документация.** `AGENTS.md` (регламент §14.1, слои), `ARCHITECTURE`, `PROJECT_STRUCTURE` §0, `CODE_CONVENTIONS`, `SIMULATION`, `CONTENT_PIPELINE`, `SAVE_PERSISTENCE` §7, `DECISIONS` D30–D34, `ROADMAP`, `DOCUMENT_INDEX`; новые `ACTION_SYSTEM`, `TESTING`, `IMPLEMENTATION_STATUS`.

## Затронутые пути

`Assets/_Project/Runtime/{Gameplay,Application,Infrastructure,Presentation,Bootstrap}` (перенос и изменения), `Assets/_Project/Editor` (namespaces), `Assets/_Project/Tests/{EditMode,PlayMode}` (обновлены, добавлены `ActionTestWorld`, `ArchitectureTests`, новые тесты кухни, леджера, сервиса, очереди), `AGENTS.md`, `Docs/Docs/*.md` (список выше). Этап «Сессия»: `Application/Session/{GameSession,GameSessionSettings}.cs`, `Bootstrap/{MainMenuScope,TextServiceFactory}.cs`, `Infrastructure/Localization/LanguagePreference.cs`, `Presentation/SceneFlow/SceneNavigator.cs`, `Presentation/UI/MainMenu/MainMenuBootstrap.cs` (удалён `MainMenuTextProvider.cs`), `Scenes/MainMenu.unity` (добавлен `MainMenuScope`, UXML меню), тесты `GameSessionTests` и `SessionLifecyclePlayTests`, ссылка `LifeSim.Infrastructure` в `LifeSim.PlayModeTests.asmdef`. Сцена `InteractionPrototype.unity` и `Action_*.asset` мной не редактировались (в рабочей копии они уже были изменены до задачи, GUID не менялись). Этап «Статусы контента»: `Gameplay/Content/{ContentStatus,ActionDefinition,RecipeDefinition,DefinitionValidation,GameDataCatalog}.cs`, `Gameplay/Actions/{ActionService,ActionAvailability}.cs`, `Gameplay/Actions/Effects/ActionEffectParser.cs`, `Gameplay/Kitchen/{KitchenService,KitchenResults}.cs`, `Infrastructure/Content/GameDataDefinitionLoader.cs`, `Presentation/Interaction/InteractionController.cs`, `Presentation/UI/Interaction/ActionMessages.cs`, `Editor/Content/GameData/{StatusChecks,GameDataValidator}.cs`, данные `Docs/Docs/GameData/{Actions,Recipes}.csv` (4 ячейки статуса) и `Assets/_Project/Content/Definitions/GameDataDefinitions.asset` (перегенерирован), тесты `ContentAvailabilityTests` (новый), `WorldObjectsPlayTests`, `KitchenTests`, `GameDataValidatorTests`, `ActionAvailabilityTests` и фикстуры с конструктором `ActionDefinition`/`RecipeDefinition`.

## Проверки

| Проверка | Результат |
|---|---|
| `unity recompile` | PASS: ошибок компиляции нет |
| EditMode (`unity command test run --mode editor`) | PASS: 384/384 (в т.ч. 7 `GameSessionTests`, 13 `WorldObjectTests`, 8 `ContentAvailabilityTests`, по 1-2 новых в `KitchenTests`, `GameDataValidatorTests`, `ActionAvailabilityTests`; 5 `HouseholdAnimationAssetsTests` из параллельной работы) |
| PlayMode (`--filter PlayTests`, все классы проекта) | PASS: 44/44 (`SessionLifecyclePlayTests` 4, `LiveHudPlayTests` 9, `ContextMenuPlayTests` 9, `InteractionPrototypePlayTests` 12, `CharacterClipPlayerPlayTests` 5, `WorldObjectsPlayTests` 5). Два теста поз (`Sit_…`, `Sleep_…`) сначала падали из-за ключей клипов `sit_loop`/`lie_loop` после параллельной правки анимации; владелец оставил `*_loop`, тесты уже ожидают их |
| Console | PASS: `groundTruth.consoleErrors = 0` |
| Ручной smoke-check в Play (клики, меню, смена языка, возврат в меню) | NOT RUN |
| Визуальная проверка, 720p/1440p | NOT RUN |

## Соответствие проблемам и сценариям

| Пункт | Статус |
|---|---|
| A01, A03, A04, A05, A06, A08, A09, A10 | PASS (тестами) |
| A02 | PASS частично: очередь в шаге мира, команды игрока через неё; UI очереди нет, автономия в сцене выключена |
| A11 | PASS: `GameSession` владеет состоянием, представления читают идентичность из неё, scope сцены не содержит игровых констант кроме настроек сессии |
| A12 | PARTIAL: код исправлен, отдельных тестов отказа `Warp`/partial path нет (T21) |
| A13 | PASS: меню на `TextService`, ожидание `isDone`, защита от двойного старта, язык общий |
| A07 | PARTIAL: экземпляры, слоты, диагностика дублей, отмена при удалении объекта — PASS; освобождение места после визуального выхода из позы не сделано |
| A14 | PASS: единый контракт доступности (статус, edition, обработчик), черновики неактивны; покрыты только каталоги Actions и Recipes, статусы ассетов/привязок не гейтят |
| T01, T02, T04–T17, T25 | PASS (EditMode) |
| T23 | PASS (EditMode + PlayMode) |
| T19, T18 | PASS (EditMode + PlayMode) |
| T27 | PASS (EditMode): повторный импорт 0/0/0, статусы и ссылки сохраняются |
| T03, T20, T26 | NOT DONE / NOT RUN |
| T21, T22 | PARTIAL |
| T24 | PARTIAL: меню и HUD используют один язык и все 13 локалей; plural/fallback покрыты тестами `TextService` |

## Оставшиеся блокеры (P0)

1. Освобождение слота после визуального выхода из позы (остаток A07, связано с T22).
2. Несколько управляемых персонажей и общий HUD (T20); тесты навигации (T21, T22).
3. Допуск остального контента: каждая новая строка `implemented` требует обработчика и теста; статусы ассетов (`asset_status`) и привязок пока не гейтят покупку еды и параметры.

## Решения

- D30–D34 в `DECISIONS.md` (согласованы задачей владельца TASK-000); D28 помечено как заменённое.
- Прототип использует `GameEdition.Full`; идентификаторы `actor.a` / `account.actor.a` задаёт `InteractionPrototypeScope` через `GameSessionSettings`, а читают представления из `GameSession`.
- **Отклонение от «два scope» (на согласование владельцу):** корневого постоянного Application-scope нет. Он потребовал бы статического хука загрузки или родительского scope между сценами; вместо этого каждая сцена строит свой scope, а общим состоянием между сценами служит только `LanguagePreference` (PlayerPrefs). Когда появятся сохранения и настройки, понадобится корневой scope; в `DECISIONS.md` запись не вносилась.
- `UIDocument` меню получил `MenuScreen.uxml` из модуля UnityTemplates (ссылка по GUID, шаблон не копировался и не менялся).
- Для невозможного состояния (повтор id, неизвестный актёр при регистрации) используются исключения, для ожидаемых отказов — typed-результаты.

## Ручные шаги для владельца

1. Открыть `MainMenu.unity`, войти в Play: «Новая жизнь» загружает игру; затем открыть `InteractionPrototype.unity`: клик-перемещение, «Сесть»/«Спать»/«Достать еду», отмена, пауза и ×3/×10, смена языка. Сохранить сцену в Editor, чтобы Unity убрал устаревшие serialized-поля (`_accountId` HUD, `_durationTicks` в `Action_*.asset`).
2. В индексе Git остаются артефакты `Assets/InitTestScene*.unity(.meta)` (статус `AD`): это временный файл тестового раннера, не часть изменений.

## Предлагаемая следующая задача

T21: проверки навигации (`CharacterMover`: отказ `Warp`, неполный путь, недостижимая цель, пауза во время позы) без изменений игровой логики. Размер S–M, зависимостей нет, анимационные файлы не затрагиваются. Остаток A07 (освобождение слота после выхода из позы, T22) лучше делать после завершения параллельной работы над анимацией.
