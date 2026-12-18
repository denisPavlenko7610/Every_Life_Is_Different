# Technical architecture — LifeSim

Версия 0.2 (TASK-000, 08.12.2026). Разделы ниже — ориентир, не требование создать все модули; раздел «Принятая архитектура» описывает фактическое устройство, фактическое дерево — [PROJECT_STRUCTURE §0](PROJECT_STRUCTURE.md).

## Принятая архитектура (D30–D34)

| Слой | Сборка | Содержит | Зависит от |
|---|---|---|---|
| Gameplay | `LifeSim.Gameplay` | правила и состояние: действия, персонажи, потребности, экономика, кухня, определения контента, часы. Без Unity | — |
| Application | `LifeSim.Application` | `SimulationRunner`, `GameClockDriver`, `TextService`. Без Unity | Gameplay |
| Infrastructure | `LifeSim.Infrastructure` | загрузка каталога GameData, чтение Unity String Table | Application, Gameplay |
| Presentation | `LifeSim.Presentation` | MonoBehaviour: камера, ввод, навигация, анимация, UI Toolkit | Application, Gameplay |
| Bootstrap | `LifeSim.Bootstrap` | RD.DependencyInjection lifetime scopes, `SimulationTicker`; единственное место, где видны конкретные реализации | все слои |

- **Владение состоянием.** Состояние мира создаёт composition root и передаёт его конструкторами: `GameClock`, `CharacterRegistry` (персонажи и их потребности), `WorldObjectRegistry` (экземпляры объектов и слоты), `Ledger`, `ActionService`, `ActionQueueService`, `KitchenService`. Сцены и представления состояния не владеют, только читают его и отправляют команды.
- **Время.** Единственный `SimulationRunner` на сессию, его продвигает `SimulationTicker`; порядок шага — [SIMULATION](SIMULATION.md). Контракт действий — [ACTION_SYSTEM](ACTION_SYSTEM.md).
- **Результаты.** Ожидаемые отказы — typed-результаты, исключения — только нарушение инварианта или неверная настройка.
- **Проверка границ.** `ArchitectureTests` (EditMode) читает asmdef: Gameplay/Application без Unity и без зависимостей вверх, Presentation не ссылается на Infrastructure, нет циклов и устаревших сборок.
- **Сессия.** `GameSession` (Application, без Unity) хранит `ControlledActorId` (по умолчанию игрок; `TryControl` принимает только зарегистрированных персонажей `CharacterControl.Player`, смена публикуется событием `ControlledActorChanged`; HUD и контроллер фильтруют по нему, мир от представлений не зависит) и владеет часами, `Ledger`, `CharacterRegistry`, `ActionService`, `ActionQueueService` и `SimulationRunner`; `StartNew` открывает счёт игрока с начальным балансом, `Dispose` отменяет исполнения, освобождает резервы и закрывает runner (`Advance` после этого ничего не делает). Идентичность игрока (`PlayerActorId`, счёт) задаёт `GameSessionSettings`, а не константы представления: `InteractionController` и `LiveHudView` берут её из сессии.
- **Scope.** Корневого постоянного Application-scope нет (отклонение от «два scope», на решение владельца): каждая сцена имеет свой `LifetimeScope`. `InteractionPrototypeScope` создаёт новую `GameSession` при загрузке сцены и освобождает её в `OnDestroy`, поэтому «новая игра → меню → новая игра» даёт независимые сессии. `MainMenuScope` регистрирует только `TextService`. Язык общий для сцен через `LanguagePreference` (PlayerPrefs, Infrastructure): `TextServiceFactory` читает его при создании и сохраняет при `LanguageChanged`.
- **Переходы.** `SceneNavigator` (Presentation) ждёт `AsyncOperation.isDone`, отвергает второй запуск и пустое имя; меню блокирует пункт «Новая жизнь» на время загрузки. Внутриигровой возврат в меню: пункт «Главное меню» в меню паузы `UiShellView`, подтверждение (маршрут `UiRoute.LeaveConfirm`, фокус на «Нет»), затем `SceneNavigator.LoadAsync` из `InteractionPrototypeScope`; сессия освобождается при выгрузке сцены. Сохранение и загрузка игры не реализованы. См. [IMPLEMENTATION_STATUS](IMPLEMENTATION_STATUS.md).

## Технологические решения

Unity URP, версия из `ProjectSettings/ProjectVersion.txt`, при новом проекте выбрать установленный стабильный релиз. PC Windows. Input System, AI Navigation, Cinemachine, Animation Rigging, Unity Test Framework — использовать только если уже установлены либо отдельно утверждены. UI Toolkit для игрового HUD и панелей, USS variables для темы. `RD.DependencyInjection` — используемый runtime DI контейнер, подключённый из sibling checkout; R3 остаётся необязательным кандидатом. Существующие Pause/Input/Tutorial/Localization/Tween/SceneFlow можно переиспользовать после инспекции кода, не переписывать и не предполагать их наличие. Addressables, Jobs/Burst/ECS, облачные сервисы — не на MVP без профилирования/основания. Простой C# runtime на десятках NPC достаточен как стартовая гипотеза.

## Структура

Предлагаемый корень, если проект пустой; существующие conventions приоритетны:

```
Assets/
  LifeSim/
    Runtime/
      Gameplay/      # pure C# data/rules, noEngineReferences (бывший Domain, D30)
      Application/   # clock, command execution, composition contracts
      Presentation/  # MonoBehaviour, Unity UI, animation, input, camera
      Infrastructure/ # file storage, asset providers, localization
    Content/         # authored definitions and catalogues
    Art/             # project-owned materials, prefabs
    Scenes/          # prototype, then production
    Editor/          # import/generation/debug tools
    Tests/           # EditMode, PlayMode with assembly definitions as needed
  ThirdParty/        # original imported assets, licenses, no runtime coupling
Docs/
Tasks/
```

Не создавать пустые папки/asmdef для будущих подсистем без задачи. Gameplay и Application — asmdef без Unity references; Application зависит от Gameplay, Presentation/Infrastructure — от Application/Gameplay, Composition Root (Bootstrap) — от конкретных реализаций. Не вводить циклические asmdef. ScriptableObject definitions преобразуются в валидированные immutable domain definitions при старте; runtime state не хранится в assets. GameObjects отображают ID и текущее состояние, не являются его владельцами.

## Модули и ответственность

| Модуль | Ответственность | Не должен делать |
|---|---|---|
| Clock | Игровые ticks, пауза и скорость | Знать потребности или UI |
| Character | Личность, состояние, навыки | Управлять камерой |
| Action | Команды, очередь, стадии, отмена | Считать рынок |
| Interaction | Доступность объектов и слотов | Принимать карьерные решения |
| AI | Кандидаты, utility, долгосрочные планы | Изменять деньги напрямую |
| Economy | Балансы, платежи, внешние потоки | Формировать произвольный текст |
| Employment | Позиции, заявки, найм, график | Выбирать анимацию |
| Social | Отношения, договоры, реакции | Раскрывать скрытые сведения |
| Knowledge/Memory | Известные факты и значимость | Перезаписывать объективные факты |
| WorldGenerator | Начальное состояние по seed | Управлять runtime UI |
| StoryDirector | Допустимые внешние команды | Принуждать NPC или обходить проверки |
| EventLog | Запись значимых фактов/причин | Сам быть источником экономики |
| Feed/Dialogue/Journal | Read models и локализованное представление | Создавать факт из текста |
| Property/Build | Владение, доступ, размещение | Менять предмет без валидных правил |
| Persistence | Snapshot, миграции, восстановление | Зависеть от сцены по имени объекта |

Команды явные: `ApplyForJob`, `AcceptJob`, `RecommendCandidate`, `InviteToEvent`, `PurchaseItem`, `QueueAction`. Результат success/rejection с reason code, эффектами и событиями. Доменные события после успешного commit. Использовать прямые вызовы между тесно связанными use cases; сообщения только там, где потребители реально независимы. UI подписывается на read models, не выполняет денежные/социальные изменения самостоятельно. Ограничить dispatch loop и рекурсию. Не внедрять CQRS/event sourcing как универсальную платформу.

## Время, состояние, деньги

Стабильные ID, целые game ticks и money minor units. Контролируемый генератор случайности с версиями/потоками; `UnityEngine.Random` только в визуальных эффектах. Списки обрабатываются в устойчивом порядке для headless тестов. Обновлять только нужные группы сущностей. При ×10 не пропускать доменные тики, ограничить backlog; визуальное перемещение может ускоряться или абстрагироваться с сохранением времени. Сигнал паузы должен останавливать симуляцию, а не полагаться только на `Time.timeScale`.

## Сохранения

Snapshot DTO: schemaVersion, generatorVersion, contentVersion, seed, clock, RNG states, world entities, relationships, agreements, knowledge, memory, event log, pending actions/slots, scheduled events, director cooldowns, pending payments. Stable IDs и ссылки через catalog, не Scene/InstanceID. JSON для прототипа; сжатие позже при измеренной необходимости. Save/load в безопасной границе тика; сначала временный файл, проверка, атомарная замена где поддерживается, предыдущая версия как backup. Не уничтожать старый файл при неудаче. Миграции последовательные, проверка отсутствующих определений и понятная ошибка. Не обещать совместимость сохранений с будущими несовместимыми версиями генератора. При восстановлении действий: либо сохранять стадию и резервации, либо безопасно отменять незавершённые действия без повторных эффектов; зафиксировать конкретный подход тестами. Настройки отдельно от world state.

## Presentation и производительность

Адаптеры для NavMesh/анимаций/видимости. Точки взаимодействия на префабах: actor pose, orientation, slot, access, fallback animation; размеры проверяются на реальных моделях. Камера и build mode отделены от simulation. Стены/крыши — явные render groups, не удаление коллизий/логического доступа. Логические позиции и прогресс пути принадлежат Gameplay; Presentation предоставляет NavMesh polyline и базовую скорость через `ITravelRouteProvider`, а executor и AI используют одно travel-time. При появлении view восстанавливает target/slot anchor, action stage и progress; Animator и transform `GameObject` не являются источником симуляционного состояния. Не скрывать фактически выполняемое действие ложной анимацией. Сначала измерять Profiler/Memory Profiler; метрики: frame time, AI evaluations, actions backlog, allocations per tick, save size, headless throughput. Целевую конфигурацию PC и fps установить после visual spike, не обещать 60 fps без замера.

## Тестирование и инструменты

EditMode: генерация, условия действий, резервация, деньги, найм, знания, причинность, сериализация. PlayMode: input/UI, камера, навигация, анимации, создание/отмена действий, загрузка сцены. Headless simulation runner использует тот же домен, не отдельные «упрощённые правила». Seed Explorer, NPC Inspector, Action Debugger, Event Graph, Economy Dashboard — минимальные read-only инструменты по мере необходимости. Логи по стабильным IDs и seed, не каждый тик в production. Автоматические тесты не заменяют ручные playtests.

## Порядок реализации

001 — art spike; 002 — минимальная сцена с клик-перемещением и 2–3 действиями; 003 — время/потребности/очередь; 004 — AI и общий исполнитель; 005 — процедурное общество, работа и деньги; 006 — социальные действия и память/причинность; 007 — новости/диалоги; далее build mode, контент, демонстрация. Каждый этап заканчивается воспроизводимым вертикальным срезом. Уточнять новые задачи отдельно. Не добавлять все системы в 001.
