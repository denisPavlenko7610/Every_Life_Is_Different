# Система действий (реализовано)

Обновлено 09.12.2026 (Task 020). Описывает фактический код в `Assets/_Project/Runtime/Gameplay/Actions`; целевые функции помечены «не реализовано». Игровые правила — [INTERACTIONS](INTERACTIONS.md), [SIMULATION](SIMULATION.md), [SAVE_PERSISTENCE](SAVE_PERSISTENCE.md).

## 1. Единственный путь исполнения

| Элемент | Тип / место | Роль |
|---|---|---|
| Definition | `Gameplay/Content/ActionDefinition` из каталога GameData (`GameDataDefinitionLoader`) | id, `Minutes`, `EffectHint`, edition. Единственный источник длительности и эффектов |
| Presentation-данные | `ActionDefinitionAsset` (Presentation) | только `id`, ключ позы, цена и флаг подтверждения; длительность и эффекты не хранит |
| Command | `ActionCommand(actorId, targetId, slotId, actionId)` | запрос исполнения; не содержит определения |
| Персонажи | `CharacterRegistry` / `Character` | явная регистрация; чтение неизвестного id не создаёт состояние (`TryGet`/`Contains`/`Get` бросает) |
| Исполнение | `ActionService` + `ActionExecution` | lifecycle, резервы, эффекты, `ExecutionChanged` |
| Очередь | `ActionQueueService` | порядок player/autonomy, пропуск недоступного, автономия |
| Шаг мира | `SimulationStepper` (1 тик = 1 игровая минута) | потребности → `ActionService.Advance(1)` → `ActionQueueService.Advance(1)` |

Параллельных обходных путей нет: HUD и контроллер не применяют эффекты и не продвигают время. Прямую команду игрока контроллер отправляет через `ActionQueueService.ReplaceCurrent` / `CancelCurrent` (явная замена текущего действия), а состояние читает через `ExecutionChanged`. Элементы очереди запускает шаг мира.

## 1а. Объекты мира, экземпляры и слоты

| Понятие | Тип / место | Правила |
|---|---|---|
| Определение | `ItemDefinition` (Items.csv, `bed_basic`) | тип предмета; единственный источник данных предмета |
| Экземпляр | `WorldObject` в `WorldObjectRegistry` (`Gameplay/World`) | `InstanceId` стабилен и уникален в мире, `DefinitionId` обязан быть в каталоге; имя `GameObject`, `GetInstanceID()` и индекс списка идентичностью не служат |
| Слот | `SlotId` в `WorldObject.SlotIds` | уникален во всём мире и принадлежит ровно одному объекту |
| Запуск | `ExecutionId` | отдельный запуск; резерв слота принадлежит ему, а не актёру |

- `Register` проверяет всё до изменения состояния: пустой или недопустимый id, неизвестное определение, повтор экземпляра, повтор слота (в том же списке или у другого объекта) бросают исключение (ошибка авторских данных), реестр при этом не меняется. Чтение неизвестного id не создаёт объект (`Contains`, `TryGet`, `Get` бросает).
- `ActionCommand.TargetId` — это `InstanceId`. `Prepare` возвращает `UnknownTarget` для незарегистрированного экземпляра и `UnknownSlot`, если слот не принадлежит этому экземпляру; оба отказа технические (текста для игрока нет, как у `UnknownActor`). Очередь отклоняет их при постановке (`Enqueue`, `Replace`), а элемент, чей объект удалён позже, пропускает с `QueueSkipReason.TargetUnavailable`.
- `WorldObjectRegistry.Remove` отменяет все активные исполнения на этом объекте (`ActionService.CancelTargeting`) и освобождает их слоты; остальные исполнения не затрагиваются.
- Сцена: `InteractionPoint` хранит `_targetId` (экземпляр), `_definitionId` (тип) и `_slotId`; `InteractionController.Start` регистрирует точки в `GameSession.Objects`, повтор id в сцене даёт исключение при старте. Подпись меню берётся из определения (`item.<definitionId>.name`).

## 2. Lifecycle

```
Submit(command)
  Prepare: актёр зарегистрирован → действие в каталоге → контент доступен (статус implemented, edition,
           Minutes > 0, обработчик эффектов) → цель и слот зарегистрированы → слот свободен для актёра
           → эффекты разбираются с учётом команды (TryParse)
  отказ → SubmitResult.Failure, текущее исполнение НЕ тронуто (T07)
  успех → отмена текущего исполнения актёра → ExecutionId "exec.N" → резерв слота на этот id
Approach  --NotifyArrived(executionId)-->  Perform  --Minutes тиков-->  Finished(Completed)
Approach  --таймаут / NotifyUnreachable-->  Finished(Failed: ApproachTimeout | Unreachable)
любая стадия --Cancel--> Finished(Cancelled)
```

- `ActionFailure`: `SlotOccupied`, `ApproachTimeout`, `Unreachable`, `UnknownActor`, `UnknownAction`, `Unavailable`, `UnknownTarget`, `UnknownSlot`.
- `Unavailable` — единый отказ для черновика, чужого edition, нулевой длительности и неизвестного обработчика (A14). Меню читает тот же контракт через `ActionService.IsContentAvailable`, очередь и автономия получают отказ из `Validate`; отдельного текста для игрока у `Unavailable` в тосте нет, пункт меню отключён с `error.action_unavailable`.
- Callback навигации идёт по `ExecutionId`. Устаревший id (замена, отмена, завершение) возвращает `false` и ничего не меняет (T08).
- Резерв слота принадлежит `ExecutionId`, а не актёру: повторное завершение или отмена старого исполнения не освобождает слот нового. Освобождение происходит ровно один раз при `Finished`.
- Повторная отправка той же команды тем же актёром заменяет его исполнение (старое → `Cancelled`).

## 3. Эффекты внутри lifecycle

`ActionEffectRun` создаётся в `Submit`, запускается в `NotifyArrived`, продвигается в `ActionService.Advance` и закрывается при `Finished`; подписка на события для применения эффектов не нужна (T10).

- Эффекты потребностей поступают пропорционально выполненным тикам (целые единицы, без дрейфа); комфорт применяется при старте `Perform` и снимается при завершении или отмене (T12).
- `Completed` фиксирует run один раз через `ActionEffectLedger` (`CommittedEffectCount`); повторные `Advance` после завершения не меняют результат (T11).
- `Cancelled`, `Failed`: уже доставленная часть остаётся, остальное не применяется, зафиксированных run нет (T06).
- Недопустимый текст эффекта (`cleanliness:+10`) отказывает на `Prepare` как `Unavailable`; исключений в рабочем пути нет.

## 4. Очередь и автономия

- Очередь на каждого зарегистрированного персонажа; элементы игрока всегда впереди автономных; `Enqueue` возвращает `EnqueueResult` (`Accepted`, `Failure`) и не принимает неизвестного актёра или действие (T13).
- Занятый слот при постановке допустим и перепроверяется при старте; недоступная цель или слот пропускают элемент с причиной (`QueueSkipReason`).
- Команда игрока прерывает автономное действие (`PlayerPriority`); `ReplaceCurrent` и `InterruptForCriticalNeed` — явные операции.
- `AutonomyMode.BasicNeeds`: предложение по критической потребности, кулдаун `autonomyCooldownTicks`, выбор действия делегатом `NeedActionChooser` (без definition в сигнатуре).
- Очередь продвигается только `SimulationStepper`; пауза часов не запускает действий (T09).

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
| visual binding | `InteractionController`: поза из `ActionDefinitionAsset.PoseKey` раскрывается в `<поза>_enter/_loop/_exit` (`CharacterClipPlayer`, нет клипа — `idle`), ходьба через `CharacterMover`, callback по `ExecutionId` |
| локализация | `action.sleep.name`, `status.approach`, `msg.slot_occupied` |
| тест | `InteractionCoreTests`, `ActionEffectsTests`, `SimulationStepperTests`, PlayMode `InteractionPrototypePlayTests` |

Сон не имеет отдельных часов: используется общий `SimulationRunner`, общий lifecycle и `NeedsState`.

### 6.2. Покупка и потребление еды

| Что | Где |
|---|---|
| definition | `Food.csv`, `Items.csv`, `Recipes.csv` → `FoodDefinition`, `ItemDefinition`, `RecipeDefinition` |
| state | `Ledger` (счета, транзакции), `Pantry` / `FoodStock` (запас), `CookingRun` |
| command | `KitchenService.Buy`, `BeginCook`, `CommitCook`, `CancelCook`, `TakeFood` (операции кухни, пока не `ActionCommand`) |
| handler | `KitchenService`: проверки до фиксации, план → commit, повтор по id возвращает прежний результат |
| query | `FoodStock.CountOf`, `Ledger.BalanceOf`, `Ledger.FindTransaction` (без побочных эффектов) |
| visual binding | не подключено к сцене |
| локализация | ключи еды `item.<id>.name`; сообщений об отказах в UI нет (не реализовано) |
| тест | `KitchenTests`, `LedgerTests` |

Покупка: неизвестный склад, переполнение, нехватка денег, повтор id с другими параметрами — typed-отказ без частичной выдачи и списания (T14, T15). Готовка резервирует ингредиенты на `CookingRun`; отмена возвращает резерв, ранний commit и чужой run отклоняются (T17). Использование еды как действия `eat` через очередь — отдельная задача.

### 6.3. Будущее социальное действие (проектное расширение, не реализовано)

`RecommendCandidate` будет: definition в каталоге действий (`target = person`), команда с `targetId` собеседника, handler в Gameplay-подсистеме найма (проверка знания вакансии, отношения и доступа), изменение заявки только в её commit, затем публикация факта в журнал событий; read model новости строится из факта, UI не создаёт его. Отдельную систему времени или исполнения создавать не нужно: `ActionService` исполняет разговорную часть, подсистема найма владеет заявкой. Классов-заглушек под этот пример не создано.

### 6.4. Сохранение и восстановление

`ActionService.CaptureSnapshot` сохраняет счётчик `exec.N`, текущие исполнения и `ActionEffectLedger`; `ActionExecutionSnapshot` хранит команду, стадию и прошедшие тики, `ActionEffectRunSnapshot` — типизированный payload эффектов, уже доставленные целые единицы и комфорт. При загрузке незавершённое действие продолжается по D22: резерв слота восстанавливается на тот же `ExecutionId`, применённая часть эффекта не повторяется, будущая часть остаётся к выполнению. `ActionQueueService` сохраняет элементы, их ID, режим автономии и кулдауны.

Поза Animator, NavMeshAgent и позиция `GameObject` не сериализуются. После загрузки Presentation должна привязаться к восстановленному действию; точный кадр анимации не обещан. Несовпадение `generatorVersion` или `contentVersion` отклоняется до построения сессии; правила восстановления описаны в [SAVE_PERSISTENCE](SAVE_PERSISTENCE.md).

## 7. Известные ограничения

- Освобождение слота происходит при логическом `Finished`, а не после визуального выхода из позы: пока персонаж выходит из кресла или кровати, место уже свободно для другого (часть A07, связано с T22). Не реализовано, затрагивает анимацию и `InteractionController`.
- Объекты регистрируются в `WorldObjectRegistry` сценой при старте контроллера; автоматического удаления при уничтожении `GameObject` нет, `Remove` вызывают явно.
- Очередь не имеет UI; в сцену подключена, но автономия выключена (`chooser` не задан).
- Списание цены действия (`ActionDefinitionAsset.Cost`) не реализовано, цена только отображается.
- Отмена при удалении цели сейчас вручную: `CancelTargeting(targetId)`; автоматической связи с жизненным циклом объекта нет.
