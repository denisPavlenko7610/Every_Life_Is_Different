# Система действий (реализовано)

Обновлено 27.12.2026. Описывает фактический код в `Assets/_Project/Runtime/Gameplay/Actions` и `Gameplay/AI`; целевые функции помечены «не реализовано». Состояние мебели принадлежит `GameSession.Homes`/`HomePlan` и входит в save snapshot (AUD-12); отдельные `RoomFurnitureLayout`/`FurnitureMoveService` удалены. UI Build & Buy и scene-transform интеграции нет. Игровые правила — [INTERACTIONS](INTERACTIONS.md), [SIMULATION](SIMULATION.md), [SAVE_PERSISTENCE](SAVE_PERSISTENCE.md).

## 1. Единственный путь исполнения

| Элемент | Тип / место | Роль |
|---|---|---|
| Definition | `Gameplay/Content/ActionDefinition` из каталога GameData (`GameDataDefinitionLoader`) | id, `Minutes`, `EffectHint`, edition, `RequiredFundsMinorUnits`, preferred trait. Для рецепта длительность берётся из `RecipeDefinition` |
| Presentation-данные | `ActionDefinitionAsset` (Presentation) | только `id`, ключ позы, цена и флаг подтверждения; длительность и эффекты не хранит |
| Command | `ActionCommand(actorId, targetId, slotId, actionId)` | одна команда для игрока и автономии; immutable список reservation-пар, первые `TargetId`/`SlotId` остаются primary target; единственный специализированный payload `FoodPurchaseRequest` разрешён только для `buy_food` |
| Персонажи | `CharacterRegistry` / `Character` | явная регистрация; чтение неизвестного id не создаёт состояние (`TryGet`/`Contains`/`Get` бросает) |
| Исполнение | `ActionService` + `ActionExecution` | lifecycle, резервы, эффекты, `ExecutionChanged`; проверки — `ActionChecks`, снимки — `ActionSnapshots` |
| Очередь | `ActionQueueService` | порядок player/autonomy, bounded wait для занятых слотов, однократный replan, пропуск недоступной команды и критическое прерывание необязательной автономии |
| Utility AI | `Gameplay/AI/NpcUtilityPlanner` + `NpcRoutineSchedule` | кандидаты, routine/obligation/trait scoring, hard filters и причина Idle; возвращает обычный `ActionCommand` |
| Шаг мира | `SimulationStepper` (1 тик = 1 игровая минута) | потребности → `ActionService.Advance(1)` → `ActionQueueService.Advance(1)` |

Параллельных обходных путей нет: HUD и контроллер не применяют эффекты и не продвигают время. Меню игрока ставит действие через `PlayerActionQueue.Enqueue`. Кнопка «Выполнить сейчас» явно заменяет текущее действие, а отмена проверяет `ExecutionId`. Состояние исполнения обновляется через `ExecutionChanged`. Элементы очереди запускает шаг мира.

В Willowbrook команда карты через `TownVisits` ставит `visit_entrance` в общую очередь по ID авторского входа. Успех определяется lifecycle действия и приходом по NavMesh. [Отчёт LD-005](../Archive/TaskLD-005_Report.md).

## 1а. Объекты мира, экземпляры и слоты

| Понятие | Тип / место | Правила |
|---|---|---|
| Определение | `ItemDefinition` (Items.csv, `bed_basic`) | тип предмета; единственный источник данных предмета |
| Экземпляр | `WorldObject` в `WorldObjectRegistry` (`Gameplay/World`) | `InstanceId` стабилен и уникален в мире, `DefinitionId` обязан быть в каталоге; имя `GameObject`, `GetInstanceID()` и индекс списка идентичностью не служат |
| Слот | `SlotId` в `WorldObject.SlotIds` | уникален во всём мире и принадлежит ровно одному объекту |
| Доступ | `WorldObject.Access` | `Accessible` по умолчанию; недоступный объект исключается из команды и Utility AI |
| Запуск | `ExecutionId` | отдельный запуск; все резервации команды принадлежат ему, а не актёру |

- `Register` проверяет всё до изменения состояния: пустой или недопустимый id, неизвестное определение, повтор экземпляра, повтор слота (в том же списке или у другого объекта) бросают исключение (ошибка авторских данных), реестр при этом не меняется. Чтение неизвестного id не создаёт объект (`Contains`, `TryGet`, `Get` бросает).
- `ActionCommand.TargetId` — это `InstanceId`. `Prepare` возвращает `UnknownTarget` для незарегистрированного экземпляра и `UnknownSlot`, если слот не принадлежит этому экземпляру; оба отказа технические (текста для игрока нет, как у `UnknownActor`). Очередь отклоняет их при постановке (`Enqueue`, `Replace`), а элемент, чей объект удалён позже, пропускает с `QueueSkipReason.TargetUnavailable`.
- Мебель хранится как `HomeFurnishing` в `HomePlan` (`GameSession.Homes`): ID, товар, координаты и поворот входят в save snapshot. `WorldObjectRegistry` отдельно владеет ID интерактивных экземпляров, слотами и логическими approach positions; прежние `RoomFurnitureLayout`/`FurnitureMoveService` удалены (AUD-12).
- `WorldObjectRegistry.Remove` отменяет все активные исполнения, у которых любая reservation-пара ссылается на этот объект (`ActionService.CancelTargeting`), и освобождает всю группу слотов; остальные исполнения не затрагиваются.
- Сцена: `InteractionPoint` хранит `_targetId` (экземпляр), `_definitionId` (тип) и `_slotId`; `InteractionController.Start` регистрирует точки в `GameSession.Objects`, повтор id в сцене даёт исключение при старте. Подпись меню берётся из определения (`item.<definitionId>.name`).
- Бытовые действия доступны по `ItemDefinition.ActionIds`, а не по ID модели. `relax` дополнительно требует primary-категорию `seat`; `play_game` требует отдельную резервацию сиденья; `watch_tv` и `read` требуют seat вместе с предметом, поддерживающим то же действие.

## 2. Lifecycle

```
Submit(command)
  Prepare: актёр зарегистрирован → действие в каталоге → контент доступен (статус implemented, edition,
           длительность/handler, minimum funds) → все пары target/slot зарегистрированы, доступны и свободны
           → эффекты разбираются с учётом команды (TryParse)
  отказ → SubmitResult.Failure, текущее исполнение НЕ тронуто (T07)
  успех → отмена текущего исполнения актёра → ExecutionId "exec.N" → атомарный резерв всех слотов на этот id
Approach  --route ticks / NotifyArrived(executionId)-->  Perform  --Minutes тиков-->  Commit (повторная проверка) --> Finished(Completed)
Approach  --таймаут / NotifyUnreachable-->  Finished(Failed: ApproachTimeout | Unreachable)
любая стадия --Cancel--> Finished(Cancelled)
```

- `ActionFailure`: `SlotOccupied`, `ApproachTimeout`, `Unreachable`, `UnknownActor`, `UnknownAction`, `Unavailable`, `UnknownTarget`, `UnknownSlot`, `TooTired`, `TooHungry`.
- `TooTired` и `TooHungry` — отказ начать тяжёлое действие (`ActionDefinition.IsHeavy`) при критической энергии или сытости; проверяется только на старте, не при повторном `Prepare`. Меню показывает `error.too_tired` / `error.too_hungry` с подсказкой `hint.*`, очередь пропускает элемент с одноимённым `QueueSkipReason`. Правила — `SIMULATION` §3.
- `Unavailable` — единый отказ для черновика, чужого edition, нулевой длительности и неизвестного обработчика (A14). Меню читает тот же контракт через `ActionService.IsContentAvailable`, очередь и автономия получают отказ из `Validate`; отдельного текста для игрока у `Unavailable` в тосте нет, пункт меню отключён с `error.action_unavailable`.
- Перед финальным игровым тиком `ActionService` повторяет `Prepare`; при отказе последний тик эффекта не доставляется, исполнение завершается `Failed` с тем же reason code. Commit и presentation не имеют отдельного обходного пути.
- Callback навигации идёт по `ExecutionId`. Устаревший id (замена, отмена, завершение) возвращает `false` и ничего не меняет (T08).
- При настроенном `ITravelRouteProvider` `ActionService` фиксирует polyline маршрута и базовую скорость, продвигает `CharacterState.Position` игровыми тиками и автоматически переводит действие в `Perform` по прибытию. Ранний `NotifyArrived` для такого маршрута отвергается; если маршрут недоступен, команда получает `Unreachable`. Без provider сохраняется явный arrival callback. Скорость маршрута — `GaitRules.UnitsPerTick` (шаг 1,5 м, бег 3 м за игровую минуту). Если симуляция уже в `Perform`, а тело ещё идёт, `CharacterView` доводит его пешком и только потом начинает позу: телепорта сквозь стены нет, результат действия от этого не зависит. Отставшее на старте или повороте тело догоняет маршрут: `GaitRules.CatchUp` ускоряет его не больше чем на 35 %, логическое время не меняется. На ×3 и ×10 `CharacterMover` ограничивает скорость у поворота, чтобы за кадр не проскочить угол. К собеседнику маршрут заканчивается за 1,1 м (`TravelRoute.StopShort`), во время разговора люди поворачиваются друг к другу.
- Люди расходятся только в представлении: `PersonTraffic` (один на `NavMeshTravelRouteProvider`) ведёт зарегистрированные `CharacterMover` — встречного обходит или пропускает тот, кто зарегистрирован позже, стоящих и сидящих обходят, стоящий в проходе отходит. Маршрут, тик прибытия и исход остаются за `ActionService`; если тело опоздало, оно дойдёт и примет позу уже во время `Perform`. Если цель совпадает с позой сидящего или лежащего, на каждом кадре движения проверяется запас хода до его капсулы. Идущий останавливается рядом, прежде чем зайти в занятую точку. При долгом взаимном заторе идущий сначала отступает, затем проходит, чтобы не зависнуть.
- Все резервации принадлежат `ExecutionId`, а не актёру: grouped reserve проверяет все слоты до мутации и получает либо весь набор, либо ни одного; повторное завершение/отмена старого исполнения не освобождает слоты нового. Cleanup освобождает набор идемпотентно.
- `ExecutionChanged` остаётся единственным сигналом lifecycle для Presentation; `InteractionController` отображает `ActionId` через semantic pose mapping. Animation event не выполняет domain commit.
- Повторная отправка той же команды тем же актёром заменяет его исполнение (старое → `Cancelled`).

## 3. Эффекты внутри lifecycle

`ActionEffectRun` создаётся в `Submit`, запускается в `NotifyArrived`, продвигается в `ActionService.Advance`, проходит повторную проверку перед `Commit` и закрывается при `Finished`; подписка на presentation-события для применения эффектов не нужна (T10).

- Эффекты потребностей поступают пропорционально выполненным тикам (целые единицы, без дрейфа); комфорт применяется при старте `Perform` и снимается при завершении или отмене (T12).
- `Completed` фиксирует run один раз через `ActionEffectLedger` (`CommittedEffectCount`); повторные `Advance` после завершения не меняют результат (T11).
- `Cancelled`, `Failed`: уже доставленная часть остаётся, остальное не применяется, зафиксированных run нет (T06).
- Недопустимый текст эффекта (`cleanliness:+10`) отказывает на `Prepare` как `Unavailable`; исключений в рабочем пути нет.

## 4. Очередь и автономия

- Очередь на каждого зарегистрированного персонажа; элементы игрока всегда впереди автономных; `Enqueue` возвращает `EnqueueResult` (`Accepted`, `Failure`) и не принимает неизвестного актёра или действие (T13).
- Занятый слот при постановке допустим и перепроверяется при старте. При конфликте элемент остаётся в очереди до освобождения слота или таймаута подхода `ActionService`, измеряемого игровыми тиками; после таймаута он пропускается с `QueueSkipReason.SlotOccupied`, затем очередь продолжает обработку.
- При первом конфликте автономная команда один раз запрашивает альтернативу через `AutonomousActionChooser`. Если альтернативный слот тоже занят, новая команда сохраняется с исходным deadline; повторного replan каждый тик нет. Порядок запуска актёров стабилен по ID, без межактёрского преимущества игрока.
- Недоступная цель пропускается с `QueueSkipReason.TargetUnavailable`; устаревшие target/slot пары проверяются до запуска.
- Команда игрока прерывает автономное действие (`PlayerPriority`). `InterruptForCriticalNeed` также вызывается автоматически при критической потребности во время автономного действия, если у игрока нет ожидающих команд; действие игрока не прерывается. Замена обновляет `ExecutionId`, публикует queue changes и не перезапускает ту же команду.
- Для NPC, перечисленных в `GameSessionSettings.NpcActorIds`, `AutonomyMode.BasicNeeds` использует `NpcUtilityPlanner`; его результат проходит ту же очередь и `ActionService`, что и команда игрока. Сессии с NPC требуют явных seed и `NpcUtilityWeights`.
- Кандидаты строятся из зарегистрированных объектов и доступных item actions. До scoring проверяются статус/edition/handler, access, reservation slots и `RequiredFundsMinorUnits`; rejection codes и breakdown всех кандидатов сохраняются в последнем решении и save snapshot.
- Score нормализован суммой весов: need effect, ближайшая obligation, общие prototype routine windows, preferred trait, длительность вместе с travel ticks и repetition; goal/social/emotion/knowledge/risk без источника нейтральны. Tie noise выбирает только среди close candidates, hysteresis и cooldown не дают переключать полезный текущий выбор при малом улучшении.
- Обычный плановый пересчёт выполняется после terminal action event или cooldown, не каждый кадр; активная автономия проверяет критические потребности каждый игровой тик. Конфликт занятого слота вызывает только описанный выше однократный replan. Prototype routines не сериализованы как персональные templates; Task 025 не включает социальные promises. Prototype-сцена NPC roster и utility profile не задаёт; панель диагностики NPC в игровом HUD отсутствует.
- Очередь продвигается только `SimulationStepper`; пауза часов не запускает действий (T09).

Live HUD читает `PlayerActionQueue`. Перестановка, удаление и запуск команды используют `QueueItemId`, отмена текущего исполнения использует `ExecutionId`. Игровая пауза оставляет перестановку и отмену доступными. [Отчёт UI-04](../Archive/TaskUI-04_Report.md).

## 5. Порядок шага (детерминизм)

`CharacterRegistry.All` отсортирован по id (`StringComparison.Ordinal`); `ActionService` обходит исполнения по id актёра. Один тик: `NeedsState.Advance` для каждого персонажа (сон замораживает расход) → `ActionService.Advance(1)` → `ActionQueueService.Advance(1)`. Время — только тики часов, `Time.deltaTime` в симуляции не используется.

## 6. Сквозные примеры

### 6.1. Сон на кровати

| Что | Где |
|---|---|
| definition | строка `sleep` в `Actions.csv` → `GameDataDefinitionsAsset` → `ActionDefinition` (480 минут, `energy:+85`) |
| state | `Character.Needs` (`NeedsState`), `SlotReservations` в `ActionService` |
| command | `ActionCommand(actor, "bed_basic", "<slot>", "sleep")` |
| handler | `ActionService.Submit` → `ActionExecution` → `ActionEffectRun` |
| query | `ActionService.IsSlotFreeFor`, `IsPerforming(actor, "sleep")` (использует шаг мира, чтобы заморозить расход) |
| visual binding | `InteractionController`: поза из `ActionDefinitionAsset.PoseKey` раскрывается в `<поза>_enter/_loop/_exit` (`CharacterClipPlayer`, нет клипа — `idle`; сидячие `eat`, `type`, `read` берут вход и выход от `sit`, см. `SeatRules.PostureOf`), ходьба через `CharacterMover`, callback по `ExecutionId` |
| локализация | `action.sleep.name`, `status.approach`, `msg.slot_occupied` |
| тест | `InteractionCoreTests`, `ActionEffectsTests`, `SimulationStepperTests`, PlayMode `InteractionPrototypePlayTests` |

Сон не имеет отдельных часов: используется общий `SimulationRunner`, общий lifecycle и `NeedsState`. Пауза останавливает движение и визуальные переходы. При закрытии сессии исполнитель отменяет действие и освобождает слот, а представление пропускает визуальный выход.

### 6.2. Покупка и потребление еды

| Что | Где |
|---|---|
| definition | `InteractionPrototypeScope` и `SavedGames` добавляют реализованное действие `buy_food`; `Food.csv`, `Items.csv`, `Recipes.csv` дают `FoodDefinition`, `ItemDefinition`, `RecipeDefinition` |
| state | `Ledger` (счета, транзакции), `Pantry` / `FoodStock` (запас), `CookingRun` |
| command | `buy_food` — `ActionCommand` с `FoodPurchaseRequest(sellerId, storageId, foodId, quantity)`; `TargetId` — холодильник в `InteractionPrototype` и городской прилавок в Willowbrook, а `StorageId` всегда указывает холодильник дома актёра |
| handler | `FoodActionHandler` проверяет зарегистрированный прилавок, доступный `fridge_basic` и совпадение `WorldObject.HomeId` с `CharacterState.HomeId`, затем вызывает `KitchenService.CanBuy`; на terminal commit покупка списывается через `KitchenService.Buy` с `ExecutionId` и игровым тиком; для recipe ингредиенты резервируются и результат выдаётся только на terminal action commit |
| query | `FoodStock.CountOf`, `Ledger.BalanceOf`, `Ledger.FindTransaction` (без побочных эффектов) |
| visual binding | `InteractionPrototype` регистрирует холодильник с `StartingStock.Standard`; в Willowbrook `WillowbrookDressingBuilder` добавляет `buy_food` рыночному прилавку, а `WillowbrookScope` регистрирует точку в сессии; `take_food` использует существующий клип `interact` |
| локализация | `buy_food` использует существующий ключ `common.buy` во всех 13 локалях; ключи еды `item.<id>.name`; отказ `Unavailable` использует `error.action_unavailable` |
| тест | `KitchenTests`, `KitchenMenuTests`, `LedgerTests` |

Дом предмета хранит `WorldObject.HomeId`. Грязная посуда остаётся в том доме, где блюдо съели; `wash_dishes` доступно и действует только у раковины этого дома. Готовка берёт продукты и оборудование только из дома, где стоит цель команды (AUD-42).

Если готовой еды в холодильнике нет, а голод критический, `take_food` выдаёт бесплатные `leftovers` через `KitchenService.TakeLeftovers`.

Покупка: для городского прилавка `ActionCommand.TargetId` не совпадает с `FoodPurchaseRequest.StorageId`; request указывает холодильник текущего дома актёра. Неизвестный склад/товар, чужой дом, отсутствие холодильника, переполнение, нехватка денег и повтор transaction ID с другими параметрами дают typed-отказ без частичной выдачи и списания. Списание и выдача выполняются только на commit; отмена до него не меняет ledger или pantry. `buy_food` использует `ExecutionId` как id транзакции и `GameClock.Tick` как время, поэтому запрос сохраняется в active/queued snapshots и не зависит от frame time. Готовка резервирует ингредиенты на `CookingRun`; отмена возвращает резерв, ранний commit и чужой run отклоняются. Цепочка `prepare_food → take_food → eat` подключена к lifecycle и NPC replan. В `InteractionPrototype` меню холодильника и в Willowbrook меню прилавка дают выбрать товар через `KitchenMenu` (продавец `external.grocery`, количество 1), меню стола — рецепт; выбранный рецепт передаётся в `ActionCommand.RecipeId` (только для готовки, пустое значение — автовыбор). Выбора продавца и количества у игрока пока нет. NPC создаёт такой же `FoodPurchaseRequest` через `FoodShopping` (SIMULATION §4) и сам выбирает количество.

### 6.3. Разговор по команде игрока (VIS-06)

- Щелчок по человеку открывает меню. Варианты даёт `SocialActionHandler.CreatePlayerChoices`: поздороваться — всегда; поговорить и познакомить с человеком рядом (до 6 м) — после знакомства; извиниться — при известном конфликте; флирт — при записанном согласии. `help`, `invite` и `send_message` в меню не выведены: у их результатов пока нет продолжения в игре.
- Занятый собеседник — `SlotOccupied`, а не `Unavailable`: просьба ждёт в очереди. Свободный досуг, выбранный автономией (`relax`, `sit`, `read`, `watch_tv`, `play_game`), собеседник прерывает, но только в момент старта разговора (`ConversationPartners`, вызывает `ActionQueueService` для команд игрока). Остальные дела не прерываются.
- Согласие решается при старте. Отказ заканчивает разговор через `ActionService.RefusalTicks` (3 минуты) и не даёт общения; HUD показывает `error.consent`. Начатая с согласия болтовня не превращается в отказ, если собеседник устал по ходу. Исчерпанный или голодный собеседник от болтовни отказывается.
- Жесты и облачка — только представление: `ConversationRules` выводит говорящего из `StageTicks` (смена каждые 4 минуты). После загрузки посреди разговора он продолжается с того же тика; отказ, загруженный до своего конца, идёт полную длительность.

### 6.3.1. Будущее социальное действие (проектное расширение, не реализовано)

`RecommendCandidate` будет: definition в каталоге действий (`target = person`), команда с `targetId` собеседника, handler в Gameplay-подсистеме найма (проверка знания вакансии, отношения и доступа), изменение заявки только в её commit, затем публикация факта в журнал событий; read model новости строится из факта, UI не создаёт его. Отдельную систему времени или исполнения создавать не нужно: `ActionService` исполняет разговорную часть, подсистема найма владеет заявкой. Классов-заглушек под этот пример не создано.

### 6.4. Сохранение и восстановление

`ActionService.CaptureSnapshot` сохраняет счётчик `exec.N`, текущие исполнения и `ActionEffectLedger`; `ActionExecutionSnapshot` хранит команду, включая типизированный `FoodPurchaseRequestSnapshot`, reservation-пары, стадию, прошедшие тики и активную polyline маршрута с базовой скоростью, `ActionEffectRunSnapshot` — типизированный payload эффектов, уже доставленные целые единицы и комфорт. `ActionQueueSnapshot` также сохраняет purchase request в ожидающей команде. Оба снимка хранят `RecipeId` выбранного рецепта; в старых сохранениях поля нет, это автовыбор. `CharacterState` сохраняет логическую позицию. При загрузке незавершённое действие продолжается по D22: вся группа слотов и progress маршрута восстанавливаются для того же `ExecutionId`, применённая часть эффекта не повторяется, будущая часть остаётся к выполнению. Отсутствующее поле reservations читается как legacy-команда с одним `TargetId`/`SlotId`; пустой legacy purchase payload считается отсутствующим; queued snapshot сохраняет те же пары и `SlotWaitStartedAtTick` (legacy-значение по умолчанию — 0).

При входе в визуальную позу представление запрашивает удержание всей группы слотов по ExecutionId. Эффекты и терминальный исход фиксируются при логическом завершении, а резерв остаётся до окончания выхода. Пауза задерживает выход и освобождение; замена может зарезервировать другой слот, но прибытие и тики подхода ждут завершения предыдущего выхода. Повторный callback по старому ExecutionId не освобождает чужой слот. В headless слот освобождается в момент завершения действия. Резерв визуального выхода после логического завершения существует только в живой сессии.

Поза Animator, NavMeshAgent и transform `GameObject` не сериализуются. После загрузки Presentation связывает view с логической позицией, текущим target/slot и стадией действия; точный кадр анимации не обещан. Несовпадение `generatorVersion` или `contentVersion` отклоняется до построения сессии; правила восстановления описаны в [SAVE_PERSISTENCE](SAVE_PERSISTENCE.md).

## 7. Известные ограничения

- Объекты регистрируются в `WorldObjectRegistry` сценой при старте контроллера; автоматического удаления при уничтожении `GameObject` нет, `Remove` вызывают явно.
- `HomePlan` сохраняет расстановку мебели; meshes, GameObject transforms и NavMesh остаются производными. UI Build & Buy, перемещение scene transforms и NavMesh-валидация approach point не реализованы.
- В сцене прототипа отсутствуют NPC roster/weights, поэтому автономный подбор действий NPC там не включён.
- Списание цены действия (`ActionDefinitionAsset.Cost`) не реализовано, цена только отображается.
- `RequiredFundsMinorUnits` остаётся общим eligibility threshold; универсальное списание action-cost не реализовано. Отдельный `buy_food` transaction проходит через `KitchenService`, как описано в §6.2. Travel-time рассчитывается только в сессиях с `ITravelRouteProvider`; без него route отсутствует, а travel component нейтрален. Goals и social/emotion/knowledge factors пока нейтральны.
- Удаление через `WorldObjectRegistry.Remove` автоматически отменяет активные действия по событию реестра; уничтожение `GameObject` само по себе не удаляет объект из реестра — вызывающая сторона по-прежнему должна вызвать `Remove`.
