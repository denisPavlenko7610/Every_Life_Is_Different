# A Life of Your Own — UI Implementation Tasks (архив исходной очереди)

Версия 1.0 · 10.12.2026. Связанный документ: UI_DESIGN.md.

> Архивная копия исходного списка. Не назначать задачи и не считать этот файл источником статусов или критериев: актуальная очередь UI и acceptance находятся в [едином списке задач, §§20 и 23](../Tasks.md#ui-ux-tasks). Визуальный контракт — в [UI_DESIGN.md](UI_DESIGN.md) и [UI_UX.md](UI_UX.md); актуальные статусы — в [PROJECT_STATUS.md](PROJECT_STATUS.md).

Это историческая версия декомпозиции, сохранённая для сверки; действующие задания берутся только из `Docs/Tasks.md`.

## 0. Цель и обязательный контекст

Заменить текущий прототип интерфейса на визуально законченный Sims-подобный UI, сохранив игровую архитектуру и переиспользуемые модули. Главный объект внимания — 3D-город и персонаж, не окна. Собственный стиль Little Life, точные ориентиры в UI_DESIGN.md: мятная/тёплая светлая палитра, портрет и очередь слева, время в центре, dock панелей справа, контекстные действия возле цели, городская карта и нижний каталог Build & Buy. Demo и Full используют одну реализацию. Первый город не урезать по геометрии ради демо.

Перед началом прочитать корневой AGENTS.md, актуальные Docs/ARCHITECTURE.md, PROJECT_STRUCTURE.md, CODING_GUIDELINES.md, SIMULATION.md, ACTION_SYSTEM.md, CONTENT_PIPELINE.md, SAVE_SYSTEM.md, TESTING.md, IMPLEMENTATION_STATUS.md, GDD.md, FUNCTIONAL_SPEC.md, LEVEL_DESIGN.md, LEVEL_DESIGN_TASKS.md и текущий UI_DESIGN.md. Названия искать по реальному репозиторию, не создавать дубликаты документов. Учесть TASK-000 и уже выполненные задачи. Важный контракт: новая функциональность интерфейса не является основанием переписывать Gameplay, менять simulation timing, баланс, сохранения или вводить второй DI. Если фундаментальная проблема блокирует задачу, исправить минимальный контракт с тестом, описать изменение и не реализовывать будущую механику в обход ROADMAP.

В предоставленном Runtime-дампе от 08.12.2026 видны следующие кандидаты на миграцию. Это не гарантия, что они остались в актуальной ветке. Найти фактические классы/аналоги и использовать их:

| Исходный класс | Что проверить и сделать |
|---|---|
| `LiveHudView` | Перенести полезные bindings clock/money/needs, заменить компоновку; убрать обращения, создающие состояние при чтении, не оставлять второй видимый HUD. |
| `InteractionHudView` | Переиспользовать обработку ошибок, меню, progress, но разделить view/presenter и actor filter; заменить старый layout на контекстный flyout и общий toast. |
| `InteractionController` | UI не вызывает Submit напрямую; работает через единый Application command/queue после TASK-000. Персонаж не владеет HUD и не двигает global clock. |
| `WorldPointerInput` | В старом дампе читает Mouse/Keyboard в Update, обрабатывает Esc и ЛКМ; согласовать с Input System/Input Context и единым UI routing, исключить двойной ввод. |
| `UiToolkitPointerBlocker` / `IPointerBlocker` | Проверить root pick, дочерние элементы, несколько панелей, координаты, drag capture, modal scrim, wheel, hidden elements. Реализовать актуальную схему, не глобальный static flag. |
| `MainMenuBootstrap` | В дампе только Play/Quit, SceneManager.LoadSceneAsync в самом меню и возврат после NextFrame; использовать GameFlow и реальное ожидание перехода. Сохранить RD.Menus если подходит, не дублировать его. |
| `MainMenuTextProvider` | Двухъязычный словарь заменить адаптером единого TextService, если TASK-000 ещё не сделал этого. |
| `TextService`, `TemplateCatalog`, `PluralRules`, `MessageFormatter` | Переиспользовать, проверить fallback, 13 языков, пользовательский locale. |
| `GameClockDriver`, `ActionQueueService`, `Ledger`, `NeedsState`, `KitchenService` | Не привязывать к UXML/USS. UI получает read models и отправляет requests, без прямой мутации. |

Нет актуальных сцен, USS/UXML и снимков интерфейса в предоставленном дампе. Codex обязан изучить реальные assets, действующие версии Unity/packages и состояние TASK-000. Не удалять файлы или делать mass rename исходя только из названий таблицы. Сохранять .meta/GUID при перемещении; не редактировать generated csproj. При невозможности запуска Unity явно отметить, что Editor/Player checks и визуальная приёмка не выполнены.

## 1. Архитектурный контракт UI

Следовать Gameplay/Application/Infrastructure/Presentation/Bootstrap. Предпочтительная организация внутри существующей структуры (адаптировать к уже принятым путям):

```text
Assets/_Project/
  Runtime/
    Application/                 # существующие use cases, read models, settings
    Gameplay/                    # правила и состояние, без Unity/UI
    Infrastructure/Localization/ # адаптеры существующего pipeline
    Presentation/
      UI/
        Shell/                   # UI routing, layers, focus, lifetime
        Common/                  # минимальные общие UI components
        Live/                    # HUD, needs, time, queue
        Interaction/             # context menu, picker, tooltip
        WorldMap/                # lot cards, markers, filters
        MainMenu/                # menu, wizard, saves
        Character/               # profile, skills, goals, relations
        Inventory/               # inventory, food/recipe/store picker
        Build/                   # toolbar, catalog, preview controls
        Career/                  # work, projects
        Phone/                   # feed, messages, calendar
        Journal/
        Finance/
        Home/
        Business/
        Settings/
        Tutorial/
        Stories/
    Bootstrap/                   # wiring only
  UI/                            # assets, not Gameplay scripts
    Styles/                      # base/theme, shared and screen USS
    Templates/                   # UXML screens + small reusable templates
    Icons/
    Fonts/
    Thumbnails/
    PanelSettings/
  Editor/                        # validators, screenshot/preview tools if needed
  Tests/                         # existing EditMode/PlayMode convention
```

Создавать папки по мере появления функций. Не вводить asmdef для каждого экрана. Если проект уже использует `Presentation/MainMenu`, допустимо сохранить его и зарегистрировать в общей структуре; выбор зафиксировать. Unity UI Toolkit, GameObject, Texture, PanelSettings, VisualElement остаются снаружи чистого Gameplay/Application. Команды и read models лежат рядом с функциональной областью Application, а не в одном гигантском UIContracts.cs. Не создавать interface на каждый presenter. Использовать VContainer из существующего composition root; UI не хранит `IObjectResolver` для произвольного получения сервисов.

Предлагаемые логические роли (названия не обязательны): `GameUiShell` — открытие/закрытие view и screen context; `UiOverlayStack` — приоритет Esc/modal/focus, не обработчик игровых действий; `LiveHudPresenter`, `ActionMenuPresenter`, `ActionQueuePresenter` — связка read models и views; `UiInputRouter` или существующий Input Context module — разделение world/camera/UI; `UiIconCatalog` — визуальные binding keys; `UiScreenState` — выбранная вкладка/фильтр/ID и scroll. Для read model UI может использовать query snapshot, DTO или небольшой view model. Не хранить DTO и mutable Gameplay state в двух независимых местах, не применять UI изменения оптимистично без корректного rollback. Для всех команд показывать result, disabled reason и busy. Не добавлять глобальный event bus, MVVM фреймворк, Redux, реактивный стек только ради интерфейса. Не мигрировать на uGUI и не строить webview для телефона.

События: UI подписывается на изменения конкретной сессии/модели/locale, обновляет view; игровые эффекты выполняются без UI. Время жизни: Application (settings, locale, menu shell при необходимости), GameSession (HUD, presenters, panel state, session query subscriptions), scene views (world bindings). При rebind/disable/dispose снять подписки, cancel outstanding UI preview/query; запоздалые результаты не должны обновлять новый мир. Запросы на смену сцен — существующий GameFlow, не direct scene load из кнопок. Unity objects и UIDocument создаются и обновляются на main thread. Вся пауза через существующий GameClock owner contract; UI только запрашивает и снимает свою причину. Не применять Time.timeScale как дублирующую систему игровой паузы.

### 1.1. Данные, локализация и Definition of Done

Для каждой новой панели заранее указать источники, идентификаторы selection, commands, validation, states, edition policy. Если backend ещё отсутствует — задача имеет blocker и не считается done; можно сделать preview-only UXML для проверки дизайна, но он не входит в рабочую навигацию. Реализованные функции доступны из реального мира. Все тексты из общего pipeline. Проверить файл UIStrings.csv (333 строки последней расширенной версии) и существующие runtime String Tables, включая prototype keys, не удалять/перегенерировать чужие ключи. Добавлять недостающие переводы на 13 языков с тем же schema/status; проверить placeholder sets, plural forms и fallback. Валидация ключей на import/build, не обходить её hardcode. Заполнять иконки/миниатюры только проверенными assets; иметь лицензионный реестр, без скриншотов Sims/фирменной графики.

Единый visual DoD: экран соответствует палитре и spacing UI_DESIGN; нет default button appearance, обрезанных primary buttons, debug labels и missing texture; читаем на дневной/ночной сцене; корректный hover/pressed/focus/disabled/loading/empty/error; 1080p + 720p compact + как минимум один длинный язык и CJK проверены; state обновляется без утечки подписок; реальные команды не обходят Application; при необходимости PlayMode test. Сохранить контрольные кадры в артефактах проверки/Docs/QA по принятому в проекте пути; не считать кадры из preview доказательством работающего Gameplay. Отчёт должен различать `implemented`, `verified`, `preview-only`, `blocked`, `not run`.

## 2. Зависимости и порядок реализации

| Задание | Содержание | Этап | Зависимость |
|---|---|---|---|
| UI-00 | Аудит и baseline | V | TASK-000 |
| UI-01 | UI design system и общий root | V | UI-00 |
| UI-02 | Routing, input, focus, pause ownership | V | UI-01 + clock/input |
| UI-03 | Live HUD, portrait, needs, time | V | UI-02 + session/read models |
| UI-04 | Action queue | V | UI-03 + action lifecycle |
| UI-05 | Контекстные действия, world feedback | V | UI-04 + interaction |
| UI-06 | Notifications и ошибки | V | UI-05 |
| UI-07 | Locale, settings, accessibility | D | UI-01/02; locale обязательна уже V |
| UI-08 | Камера, 3D city map, lot detail | D | UI-02/03 + level camera/city IDs |
| UI-09 | Главное меню, пауза, saves | D | UI-02/07 + GameFlow/save API |
| UI-10 | Wizard создания жизни | D | UI-09 + generator/character setup |
| UI-11 | Inventory, food, shop, recipe picker | D | UI-05 + kitchen/ledger |
| UI-12 | Build & Buy | D/F | UI-08/11 + placement/transactions |
| UI-13 | Profile, skills, goals, mood | D/F | UI-03 + character features |
| UI-14 | Relations, social, household | D/F | UI-05/13 + social features |
| UI-15 | Career, vacancies, projects | D/F | UI-05 + employment/project features |
| UI-16 | Phone, feed, messages, calendar | D | UI-06/14/15 + event/schedule data |
| UI-17 | Finance, home, housing | D/F | UI-08/11/12 + finance/housing |
| UI-18 | Journal и story choices | D/F/S | UI-06/16 + knowledge/facts/story |
| UI-19 | Business & publications | F | UI-15/17 + actual systems |
| UI-20 | Tutorial и Demo summary | D | необходимые D screens + demo policy |
| UI-21 | Release polish, full edition, regression | D/F | все активные задачи из этапа |

UI-00–06 — первый законченный UI-срез, работающий на текущих механиках. После него визуальная проверка пользователя перед масштабированием. UI-07 и дальнейшие задачи можно выполнять по реальным зависимостям ROADMAP; не ждать реализации всего бизнеса ради меню и настроек. Часть локализации/доступности обязательна в каждом экране с UI-01. Full не требует повторной реализации UI-00–18: расширяются данные и поддерживаемые команды. UI-21 выполнять отдельно для демо и затем полной версии. При конфликте с LEVEL_DESIGN_TASKS не создавать новые экземпляры camera controller, input context, placement service; переиспользовать существующие реализации. Технический этап не считать feature-complete только по внешнему виду.

## 3. UI-00 — Аудит и baseline

**Цель:** установить, что реально существует, и исключить работу по устаревшему дампу.

**Сделать:** изучить asmdefs, Runtime, Editor importers, ProjectSettings, package manifests, scenes/prefabs, UIDocument и PanelSettings, UXML/USS, локализацию и fonts, существующие тесты/инструкции. Установить актуальные GameFlow, pause, input, ActionQueue API, active actor ownership, error contracts и статус TASK-000. Найти дублирующие HUD/menus, повторные подписки и hardcoded keys, прямые изменения Gameplay из MonoBehaviour, старые Update/input. Проверить source control status; не откатывать незакоммиченные изменения пользователя. Зафиксировать список файлов для миграции и зависимости; не делать массовую перестройку без необходимости.

Снять baseline реальной игры: main menu, HUD, context menu, дневная/ночная сцена (если доступна), 1920×1080/720p. Записать доступные данные, визуальные проблемы и время кадра/allocations в одинаковом сценарии, если Profiler доступен. Не придумывать измерения. Проверить UIStrings key coverage и CJK fonts; составить список missing keys с источниками. Провести инвентаризацию свободных иконок и шрифтов, не скачивать неизвестные пакеты без проверки лицензий и потребности.

**Результат:** краткий раздел аудита в IMPLEMENTATION_STATUS или отдельном QA отчёте, migration map, список blockers. Если TASK-000 не закончен, не масштабировать UI на обходные сервисы; начать только style/template preview, а фундамент исправить по его требованиям. Приёмка — Codex может назвать актуальный источник состояния каждого существующего HUD элемента и место отправки команды.

## 4. UI-01 — Design System и общие компоненты

**Цель:** получить единую красивую визуальную систему, которую последующие задачи используют без ручной настройки десятков кнопок.

**Сделать:** создать общий stylesheet tokens/colors, typography, spacing, radius, controls, focus/hover/pressed/disabled. Использовать поддерживаемый текущей версией Unity USS синтаксис; если custom properties/переиспользование не поддерживаются для конкретного свойства, выбрать простой generated/shared stylesheet, без самодельного CSS engine. Выбрать один PanelSettings scaling policy: reference 1920×1080, измерить размеры при 720p/1440p, не смешивать двойное scale. Обеспечить font fallbacks для 13 языков, проверить лицензии и glyphs. Создать общий icon catalog с semantic keys и fallback. Иконки в одном стиле; не использовать внешние URLs, emoji как основной набор или растровые надписи. UI assets должны работать офлайн.

Создать UXML/USS для базовых компонентов: buttons, icon toggles, header, card, badge, progress/need row, action tile, scroll list, grid, search field, modal, tooltip, toast, empty/error/loading state. Не делать отдельный MonoBehaviour для каждого Label. В preview scene/panel показать все состояния, длинные labels, dark/light world backdrop. Preview исключить из release build. Настроить root layers: non-picking world overlay, HUD, panel, context, tooltip, toast, modal, loading. Декоративные child elements не блокируют world pointer; активная область панели блокирует. Основные размеры и цвета взять из UI_DESIGN, отклонения записать с причиной. Не пытаться реализовать сразу готовые экраны будущего бизнеса.

**Приёмка:** один набор styles/templates используется минимум двумя реальными компонентами последующих задач; на preview keyboard focus видим, disabled отличим, 13 языков можно подставлять без hardcode, длинная кнопка переносится/показывается полностью. Файлы находятся в существующей UI asset структуре. Не вводить новый runtime package без необходимости.

## 5. UI-02 — Shell, routing, ввод и управление паузой

**Цель:** сделать надёжную основу навигации без конфликтов кликов с миром и камерой.

**Сделать:** внедрить один владелец UI overlay stack и mode routing (`Live`, `Map`, `Build`, `Pause`, `Loading`, blocking modal), использовать existing input context module. Определить приоритеты из UI_DESIGN §15. Esc обрабатывается один раз; закрытие picker, context, ghost, dock, pause последовательно. При открытии modal запомнить focus и вернуть после закрытия, блокировать все world commands, ловить pointer down/up/drag/wheel по правильному context. Прокрутка списка не масштабирует камеру. Transparent root не перекрывает весь мир, overlay scrim перекрывает полностью. Проверить ScreenToPanel conversion, PanelSettings scale, Y inversion, несколько UIDocument/overlays если используются. При drag capture не выпускать world click на release. Никаких `if(Mouse.current...)` в каждом экране, использовать существующие Input Actions и один route. Modal не подменяет pause; обычная user pause оставляет camera и planning input доступными.

Общие команды открытия screen/detail по stable ID; один dock, deep links и Back stack. Не строить универсальный navigation framework на reflection, достаточно простого router. State фильтра/selection/scroll хранить в UI lifetime, не в Gameplay save без специальной причины. При смене сессии закрыть старые панели, снять pause owners, очистить подписки, cancel pending view tasks; не снимать чужую паузу. Проверить reentrant callbacks, double click, disabled controls и focus text fields.

**Приёмка:** клик по HUD не двигает героя; клик по миру вне UI работает; modal перехватывает и wheel, и keyboard; Esc не вызывает двойное действие; закрытие Build/Pause не снимает manual pause; при перезагрузке сцены нет duplicate UI root, retained subscriptions или активной старой сессии. EditMode tests для state routing/pause policy, PlayMode для pointer и keyboard.

## 6. UI-03 — Основной Live HUD

**Цель:** заменить вид текущего прототипа на полноценный жанровый HUD. Это первый настоящий визуальный milestone.

**Сделать:** UXML/USS layout по §3: раздельные группы у краёв; портрет 96–112, имя, краткий статус, деньги; time controls в центре; right life dock с компактными needs; toolbar камеры сверху; минимальные shortcuts. Не размещать неподдерживаемые иконки всех будущих функций. Использовать existing portrait asset или простой стилизованный silhouette fallback; 3D render preview для портрета — отдельный ограниченный кэш, не live camera на каждого NPC. Клик portrait фокусирует камеру по существующему API; клик balance открывает finance только если доступен, иначе tooltip без ложного действия. Статус берётся из active action, mood появляется при готовности emotion model.

Привязать данные текущего игрока по стабильному ID, а не DefaultActorId из старого HUD. Read models включают время, реальные speed/pause owners, money, needs, action summary. Согласовать Hunger=сытость и видимый день 1. Пять потребностей сейчас, не рисовать несуществующие шестую/седьмую. Цвет + icon + текст для warning/critical. Обновлять нужды и clock по изменению tick, деньги по revision, buttons по state; кэшировать last displayed values, не пересоздавать rows в Update. При смене locale переформатировать числа и тексты; не пересоздавать state. Time buttons вызывают соответствующий use case, а не напрямую GameClockDriver.Advance. Проверить паузу и ×1/3/10.

**Приёмка:** два screenshot 1080p (день/ночь) и 720p compact, интерфейс не закрывает центр, bar и цифры совпадают с реальным Gameplay, нет лишнего debug текста. Один и 24 NPC не меняют время из-за HUD. Открытие/закрытие панели не создаёт NeedsState. HUD остаётся на герое при действиях соседа. На паузе UI работает и не меняет world time. Не удалить старые bindings до миграции; после миграции оставить один действующий HUD.

## 7. UI-04 — Очередь действий

**Цель:** ощущение управления персонажем как в life sim, а не «одна кнопка = мгновенная замена».

**Сделать:** показать Current tile, следующие 4, overflow, progress, action name/target, stage, cancel/remove. Read model: actorId, executionId, queueItemId, actionKey, target label, source, actual stage/result, progress, allowed commands. Не хранить очередь в List<VisualElement> как источник истины. Current и pending разделены; reorder stable ID, keyboard alternative; если reorder невозможен, handle скрыт. Новые действия через Application enqueue; явный replace с учётом правил, массовое clear отдельно. При queue update diff by ID; не переиспользовать callback старого элемента после recycling. Реальные стадии approach/wait/perform/finished отображать локализованно. Прогресс интерполировать только между известными значениями, завершение только после результата.

**Приёмка:** поставить сон, еду, отдых в очередь; переставить два pending; отменить одно; наблюдать реальное исполнение. Повторный callback одного tile не отменяет другое действие; stale executionId безопасно отклоняется. Два NPC не смешивают очереди. При target lost/slot conflict причина видима. На паузе допустимые изменения очереди работают, действия не стартуют в обход tick policy. Проверить overflow и long text.

## 8. UI-05 — Контекстное меню, выбор и world feedback

**Цель:** главным взаимодействием становится клик по объектам и персонажам.

**Сделать:** адаптировать существующий InteractionHudView или его преемник к общей view/presenter схеме. По hit/selection из world adapter получать target/slot IDs, доступные action options из Application. Показывать компактный веер 3–6 действий или list flyout; для длинных labels/малого экрана fallback; clamp position, группировка только при необходимости. Стандартный UXML+buttons достаточен, без custom radial geometry. Tooltip: requirement, duration, cost, reason, доступность, известный риск. Disabled item имеет объяснение через отдельный reason view, даже если disabled UI Toolkit element не получает hover. Скрыть черновые/full-only items, временно заблокированные показывать с причиной. При выборе — picker/confirm если нужно, затем application enqueue. Повторная проверка в backend обязательна. Не резервировать resources при показе меню. Если target destroyed, закрыть без исключения. Camera movement/selection policy явно определить: меню привязано к target пока видим либо закрывается при pan, без прыжков в центр.

Добавить hover/selection marker, player ring и короткую contextual caption. Не включать outline у всех objects каждый frame; применять к current selection. World-space labels не открывают скрытый интерьер. NPC menu использует тот же шаблон с social actions при наличии; до social feature не рисовать fake options. Mouse world clicks обрабатываются UI-02, отмена через Esc stack. Настроить actions хотя бы для 3 реально работающих объектов текущего прототипа (например кровать/кресло/компьютер по доступности), не придумывать рецепты/деньги ради теста.

**Приёмка:** объект на краю экрана открывает доступное меню; клик в menu не вызывает move; недоступное действие объясняется, после изменения баланса/слота проверка обновляется; action идет в queue; исчезновение цели и смена locale безопасны. Проверить 720p, длинный немецкий, CJK. Screenshot контекстного меню рядом с объектом. До начала новых экранов пользователь принимает внешний вид UI-03–05.

## 9. UI-06 — Уведомления, ошибки и обратная связь

**Цель:** игрок понимает последствия, но не получает поток сообщений при ×10.

**Сделать:** единые Toast/Notice components и presenter. Типы info/success/warning/error/important, category, message key + typed args, correlation/fact ID, time, optional deep link; не создавать универсальный bus. Ошибка команды отображается один раз из authoritative result. Toast не является источником факта; уведомления из реальных gameplay events/queries. Max 2 видимых, cooldown/grouping для повторов, короткие unscaled durations, важные сроки сохраняются в feed/reminder при наличии. Не маскировать ошибки, требующие действия, автоисчезающим toast. Modal confirmation для крупных/необратимых действий, не для каждого use. Финансовый результат отображать только после успешной транзакции. Учитывать locale change и session switch, остановить scheduled timers при dispose.

**Приёмка:** воспроизвести unreachable, busy, insufficient funds и success; каждый имеет локализованную причину; ×10 не создаёт десятки одинаковых уведомлений; при pause toast закрывается по unscaled time; закрытие не отменяет действие. Если feed ещё отсутствует, держать небольшой UI notification history только для уведомлений, не имитировать историю мира; расширить в UI-16.

## 10. UI-07 — Настройки, локализация и доступность

**Цель:** общий экран настроек и полноценное использование текущих 13 языков.

**Сделать:** адаптировать существующий Settings storage/service, не создавать второй PlayerPrefs profile. Разделы graphics/audio/input/UI/game/language согласно UI_DESIGN §14. Неподдерживаемые настройки не показывать. Применение display changes с подтверждением и rollback по unscaled timer; реальный supported resolution list; AudioMixer при наличии, не создавать 6 несовместимых источников громкости. Input bindings через существующий rebind service; отмена, conflicts, reset, сохранение. UI scale, text scale, reduced motion и notice preferences; compact/overflow для 720p и 150%. Autonomy via Application; не изменять настройки другого actor.

Унифицировать locale в menu/live/settings; проверить адаптер RD.Menus, fallback release, plural language, placeholders, CJK fonts. Ввести editor validation используемых keys и набор regression test fixtures. Смена языка на открытой панели сохраняет selection/scroll/queue; не reload scene. Native locale names. При новом ключе дополнить текущий CSV на 13 языках; не помечать машинный перевод как проверенный носителем. Pseudo-localization и stress layout test. Focus navigation с keyboard, modal default cancel, tooltips доступны с keyboard; accessibility labels где реально поддержаны Unity, не заявлять поддержку экранных дикторов без проверки.

**Приёмка:** смена языка в меню и live, перезапуск приложения сохраняет setting; timeout графического подтверждения возвращает прежний display; UI/keyboard работают в pause; 720p/150% основные команды доступны; CJK без tofu, длинные строки не закрывают важные controls. Проверить 13 locale codes и placeholders. Ни один текст старого MainMenuTextProvider не остаётся независимым источником.

## 11. UI-08 — Камера и интерактивная карта города

**Цель:** реализовать Sims-подобный обзор карты с выбором любого дома и посещением через общий мир.

**Зависимости:** LEVEL_DESIGN и соответствующие задачи camera/lot manifest/navigation. Не писать второй CameraController.

**Сделать:** top toolbar с map/focus/walls/floor при поддержке, 360° rotate/zoom/pan — существующий input. Map mode вызывает camera fit-to-bounds по текущему CityDefinition, сохраняет предыдущий ракурс и возвращает при выходе. UI не меняет player position. Показывать lot labels по metadata, фильтры/легенду, known people/place search, lot selection и detail card. Willowbrook 12 участков и 5 public places берутся из реального manifest; не hardcode IDs или позиции. Подготовить тот же экран для Cedar Hills без копии UXML. Привязка markers к world→screen, screen-safe clamping/overlap, display distance; pointer blockers только на активных marker controls. Отдельные команды Focus (камера), Visit (ActionRequest), Contact (если доступно), Go home. Если закрыто/нет прав — reason, не телепорт. Карта не раскрывает неизвестных жильцов и скрытые events. Дом/город wall states согласовать с LevelDesign, без отключения colliders.

**Приёмка:** открыть M, увидеть весь город или доступный fit, кликнуть соседний дом, сфокусировать и вернуться; игрок физически не переместился от focus; Visit запускает путь; чужой interior скрыт; map labels сохраняют верные ID после смены языка; длинные labels и ultrawide не закрывают HUD. Тестить тот же view на второй city fixture или фактической второй карте, если готова. Снимок 3D-карты обязателен для приёмки.

## 12. UI-09 — Главное меню, пауза и сохранения

**Цель:** первое впечатление готовой игры, корректный переход между сессиями.

**Сделать:** оформить MainMenu в Little Life style, использовать реальный кадр/фон города или простой placeholder собственного art до готовности; RD.Menus оставить, если позволяет компоновку, общую локализацию и GameFlow. Continue/New life/Load/Settings/Credits/Quit. Continue выбирает latest compatible slot по реальным metadata; не прямой SceneManager call. GameFlow ожидается до завершения, busy/error/return state. Credits из лицензий/авторов. Demo badge и Steam links только реальные. Pause overlay в live с resume/save/load/settings/main menu/quit; собственный pause owner. Slot list: name/city/game day/last saved/version/edition/thumb, autosave; confirm overwrite/delete, incompatible reason, export/import только при реальном контракте. Не делать пустое меню Save с success toast без файла.

**Приёмка:** New Life открывает wizard (или временно существующий валидный flow, явно документированный до UI-10), Continue отсутствует без save; создать/загрузить слот при готовом save service; переход не запускается дважды; cancel exit возвращает мир с прежней паузой; сессии независимы. Если Save API ещё нет, UI-09 может принять только menu/pause подэтап, slots остаются blocked. Визуальные кадры меню, pause, slots после интеграции.

## 13. UI-10 — New Life Wizard

**Цель:** выбор города, внешности и характера перед новой жизнью.

**Сделать:** 4-step shell: City/World options; Appearance; Personality; Review. Stable draft state, local validation + Application validation. City cards из CityDefinition, доступность edition; Willowbrook идентичен Demo/Full; остальные города видимы только по утверждённой политике. Seed randomize/copy, сложность и интенсивность из реальных параметров. 3D appearance preview — отдельный view без регистрации в session, совместимость одежды и скелета из bindings, случайный выбор через rules; ограничить preview allocations и очистить RenderTexture при выходе. Если custom appearance ещё не готов, использовать реально доступные preset cards и честно указать ограничение. Имя сохранять оригинальным пользовательским текстом; Names.csv для random names, не локализовать identity. Traits/interests ограничить 2+2 по GDD, несовместимость и причины. Review не генерирует неизвестный мир заранее; итоговая команда вызывает генератор один раз. Loading state, cancel/retry по возможностям, partial world не становится активным. Не создавать все будущие стартовые сценарии прямо из UI.

**Приёмка:** шаг назад сохраняет выбор; invalid input не запускает новую игру; Demo не может выбрать Full city; одинаковый интерфейс двух editions; cancel cleanup preview; new session не наследует старые ресурсы. Не показывать random progress percent. Снимки city picker и appearance. При отсутствии генератора/UI-10 blocked, не внедрять альтернативный генератор внутри wizard.

## 14. UI-11 — Инвентарь, продукты, магазин, рецепты

**Цель:** сделать повседневную жизнь видимой и управляемой через предметы, а не debug кнопки.

**Сделать:** реализовать общий grid/list предметов, фильтр категории и доступного storage, selection по stack/item ID, quantity, detail и команды. Продукты из FoodDefinition, рецепты из RecipeDefinition, UI labels и icon bindings из общего pipeline. Не копировать цены/эффекты в UXML. Fridge context menu открывает picker еды с доступным количеством и recipe picker с ингредиентами, оборудованием, временем и требованиями. Не создавать `Pantry.StockOf` при открытии неизвестного storage. Покупка: quantity + price/total, счёт, destination, проверка доступности, подтверждение, busy/result. Перемещение/потребление/готовка через Application, `ExecutionId` и общий action lifecycle; UI не начисляет сытость и не списывает деньги. При изменении запаса между открытием и commit показать actual failure и сохранить выбор. Отмена действий соблюдает правила резерваций. Список виртуализировать, thumbnail cache ограничить; использовать fallback category icon, пока asset не проверен. Состояние фильтров хранить только в UI.

**Приёмка:** покупка с достаточным/недостаточным балансом; готовка доступного рецепта и недоступного из-за ингредиентов; отмена приготовления; истечение/занятие ресурса после открытия picker; два NPC не получают один и тот же предмет. При ошибке UI и ledger/stock совпадают; нельзя купить дважды от double click. Проверить empty storage, длинные названия, scroll и 720p. Не реализовывать полноценное item durability ради инвентаря.

## 15. UI-12 — Build & Buy

**Цель:** создать отдельный красивый режим покупки и перестановки мебели в доме/дворе, знакомый игрокам life sim.

**Зависимости:** LEVEL_DESIGN_TASKS placement/nav/lot permissions и Application transactions. Сначала базовые предметы с проверенными footprints/слотами. Не создавать второй placement engine в UI.

**Сделать:** отдельный build context, собственный pause owner, сохранение camera/walls state и возврат при выходе. Верхняя панель режима и баланса, нижний collapsible catalog, категории слева, virtualized grid в центре, detail справа. На 720p detail — drawer. Команды Buy/Move/Sell/Rotate/Cancel/Done. Фильтры по категории/цене/доступности; ID и visual bindings из каталога. В режиме preview использовать существующий ghost/validation и сетку LEVEL_DESIGN, показывать actual rejected reason: границы, проход, деньги, permissions, occupied. UI не делает эвристический зелёный цвет вместо проверки правил. Q/E вращают выбранный объект только в build context, camera rotate доступен другим существующим gesture. Клик по catalog не размещает мебель; ЛКМ по миру только с валидным preview вызывает команду. Buy и sell подтверждаются по согласованной политике; move сохраняет существующий экземпляр. При отмене ghost уничтожается без изменения state, при commit UI строится из результата и actual state. Undo — скрыть, пока нет реальной компенсирующей операции. Не добавлять свободное строительство стен или бесконечную перестройку NavMesh.

**Приёмка:** купить кровать/стул, поставить с поворотом, переместить, продать принадлежащий герою предмет; не закрыть проход; не продать занятый/арендованный предмет без разрешения; cancel не списывает баланс; смена режима не запускает обычный MoveRequest; в чужом доме build недоступен. Manual pause сохраняется после Done. Повторить на втором участке. Контрольные кадры: открытый каталог, валидный и запрещённый ghost, итоговый интерьер; без фактической геометрии задача только preview. Тестировать при 720p и большом каталоге.

## 16. UI-13 — Профиль, навыки, желания и настроение

**Цель:** ощущение личности и прогрессии героя без таблиц десятков коэффициентов.

**Сделать:** reuse life dock и общие карточки. Profile: имя/аватар, черты, интересы, ценности, известный статус, редактирование только при наличии соответствующих команд. Skill rows: icon/name/level 0–10, прогресс и реальное unlock description; раскрытие detail с доступным способом практики. Goals: активные и завершённые, pin/unpin, optional deadline, текущий progress/steps по фактам. Не рисовать проценты для нечисловых целей. Mood: dominant emotion, известные факторы с источниками/сроком; tooltip к HUD portrait. До emotion feature показывать реальный action status. Все источники через query, не вычислять уровень из собственных UI XP counters. Использовать каталоги Skills, Traits, Interests, Values, Goals, Emotions только для активных определений; draft не появится из-за одного CSV. Selection и filter stable.

**Приёмка:** практика повышает skill только через gameplay; unlock отображается после фактического результата; исчезнувшее желание не оставляет broken pin; при смене языка сохраняется progress и выбор. Пропущенные системы скрыты. Проверить 13 языков и repeated panel lifecycle. Не вводить skill tree, эмоции или генератор целей как часть UI-задачи.

## 17. UI-14 — Отношения и домохозяйство

**Цель:** знакомиться и поддерживать связи в живом мире, видеть известные отношения, а не глобальный граф всех секретов.

**Сделать:** contacts list с портретами, фильтры (все/друзья/соседи/коллеги/семья при наличии), detail с известной информацией и совместными фактами. Действия «Позвонить», «Пригласить», «Встретиться», «Обсудить…» вызывают social intent; picker встречи задаёт место/время из доступного списка, календарь использует тот же ID. Взаимодействие рядом с NPC через UI-05 menu, тот же presenter для reasons. Отображать relationship categories по knowledge policy, не раскрывать внутренние NPC scores/скрытую романтику. Принятое/отклонённое предложение и отмена — actual result, не немедленное изменение статуса. Full: household page с членством, совместными планами, known budget/permissions, предложение переезда/брака/расставания через подтверждение и согласие. Не позволять переключать управляемого героя на всех NPC. Без поддержки feature элементы отсутствуют. Не реализовывать семью с детьми в этой задаче.

**Приёмка:** познакомиться через world click, увидеть нового contact; отправить приглашение и получить реальный ответ; отклонённое приглашение не превращается в accepted event. Не раскрываются неизвестные отношения. Удалившийся контакт/переезд/истечение предложения не ломают выбор. Full: другой взрослый автономен, изменение бюджета/членства только после согласованной операции. Если social backend готов частично, выполнить соответствующий подэтап и указать остальное blocked.

## 18. UI-15 — Вакансии, карьера, фриланс и проекты

**Цель:** показать карьерные решения и возможность зарабатывать без изобретения отдельной UI игры для каждой профессии.

**Сделать:** career dock с текущей работой/безработицей, графиком, оплатой и доступной сменой. Job list/detail, сортировка по salary/time/skill, статус, срок, role/employer, location; кнопка заявки/ответа/увольнения с typed result. Availability и edition из Application. Offer confirmation показывает условия, известные конфликты; deadline revalidation. Не использовать вероятность принятия в UI, если knowledge model её не публикует. Проекты: один общий list/detail для заказов и work sessions; progress/quality/cost/deadline из реального проекта; «Начать», «Работать», «Отправить», «Отказаться». Работать через общий executor и equipment requirements, не UI timer. Добавить deep link из телефона/новостей, когда UI-16 готов, без дублирующего окна. Позднее публикации расширяются UI-19. Если система трудоустройства ещё не реализована, не создавать фиктивные карточки со случайными зарплатами в Player.

**Приёмка:** вакансия → заявка → фактический результат; двойной клик не создаёт две заявки; закрытая вакансия сохраняет historical status; смена отображается в HUD/calendar по одному источнику; работа над заказом идёт при закрытой панели и останавливается по игровым правилам; отсутствие компьютера объясняется. Проверить фильтры/scroll и expired offer.

## 19. UI-16 — Телефон, Life Feed, сообщения и календарь

**Цель:** создать второй основной способ взаимодействовать с городом, не заменяя им 3D-мир.

**Сделать:** стилизованный phone drawer с home grid и общим route stack. Иконки News/Messages/Contacts/Calendar/Jobs/Home/Finance только если доступны. Deep links маршрутизируют существующие views, не дублируют карьерные/социальные модели. Feed: list/card с category, title, body preview, time, known participants, actual CTA/expired reason; фильтры, read/unread, detail. Сортировать по принятой политике приоритета/времени, сохранять выбор. Сообщения: known conversation list, thread, templated replies, accept/decline/reschedule. Не добавлять free text chat/LLM. Calendar: список ближайших событий + недельная сетка, date navigation, shift/meeting/payment/project markers, conflict labels, detail и map link. Все даты игровые, кроме metadata реального сохранения. Существующий NoticePresenter из UI-06 становится входом в feed или соответствующий detail, не создаёт новый факт. Маркировать expired и unavailable. Не показывать скрытые события/слух как факт. Важное уведомление не пропадает из истории лишь потому, что toast закрылся.

**Приёмка:** сообщение о вакансии ведёт к правильной job ID, истекшая ссылка объясняет статус; ответ на приглашение меняет сообщения и календарь по одному ID; unread count актуален; два независимых контакта не смешивают threads; ускорение не затапливает экран; pause не двигает календарь. Проверить deep link Back, compact drawer, long text, privacy. UI-16 не создаёт Story Director, а подключается к нему.

## 20. UI-17 — Финансы, дом и объявления о жилье

**Цель:** дать игроку ясное понимание бюджета, аренды и возможностей переезда.

**Сделать:** Finance panel с actual balance, ближайшим платежом, income/expenses totals, ledger list с category/date/amount/cause/account; фильтр периода и категорий, раздельные accounts при правах. Использовать Money/formatter и read model, не вычислять balance из видимого subset. Оплата через Application, confirmation, busy, actual transaction result. Не обещать гарантированный доход или свободные деньги из будущих платежей. Home panel: адрес, dwelling, договор, жильцы, ближайший срок, focus/go home/build. Listings: актуальные предложения с ценой/размером/вместимостью, availability, map preview, inspection; confirm move с расходами и условиями, сохраняет старое состояние при отказе. В Full — общий бюджет/счёт по реальным соглашениям, не отображать личные счета NPC без доступа. Не делать межгородские поездки через UI. Если housing backend ограничен только текущим домом, отложить listings и move.

**Приёмка:** сумма в finance совпадает с ledger и HUD, смена периода не меняет balance; неуспешная/повторная оплата не дублирует списание; чужое жильё не редактируется; focus отдельно от move; закрытое объявление не принимается; ошибка переезда сохраняет жильё. Проверить negative/zero money formatting и длинные валютные значения.

## 21. UI-18 — Хроника, диалоги и выборы истории

**Цель:** сделать уникальную особенность игры — последствия поступков и редкие истории — понятной игроку.

**Сделать:** Journal timeline с фильтрами и detail известных facts; actual causal edges и различие способствования/прямой причины; не выводить связи только из времени события. Использовать read model, соответствующую knowledge visibility. Показать participants, location, time, related facts, pin/album только при поддержке. Короткие world dialogue bubbles из локализованных templates и actual social outcomes, ограничить количество одновременных. StoryChoice modal/nonblocking card: story instance/stage ID, localized title/body, known deadline, choices and availability, refuse/defer при правилах, result. Не ставить паузу для каждого события, блокирующая история владеет собственным pause owner. При expiry обновлять choices. Не выбирать default скрытно при закрытии. UnusualEvents/ использует тот же view + optional theme accent; mode toggle только через implemented policy. Не вводить особый UFO quest manager. Не показывать причину/инопланетянина раньше известного факта.

**Приёмка:** реальный факт появляется в журнале один раз; скрытая информация не отображается; связь ведёт к актуальному known fact; выбор просроченного события отклоняется; отмена/отказ отражаются корректно; фантастика отключена — её UI не появляется. Тестировать длинные переводы, несколько событий при ускорении, pause owner, session switch. Отсутствующий story engine — blocker для выбора, не повод создавать его внутри presenter.

## 22. UI-19 — Публикации и управление бизнесом (Full)

**Цель:** расширить общие панели на долгосрочную жизнь, не перегружая демо.

**Сделать:** publications tab в Projects: published work cards, actual quality, demand, revenue/sales/views в согласованных единицах, history, next actions. Не генерировать показатели в UI. Business drawer 600–800 или общий shell page: обзор, staff, assortment, закупки, финансы. Начать с кафе. Владелец и разрешения проверяются. Staff commands — предложения найма/увольнения/смены через use cases, реальная оплата и состояние договора. Изменение цены/закупки — валидировать до commit, показать source account; не списывать деньги из личного счёта без явного правила. Close/sell confirmation с известными последствиями. Read models разделяют personal и business ledger. Повторно использовать card/list/filter/dialog/finance components, графики optional. Не делать по панели на каждый BusinessTypes.csv. Demo не показывает неинтегрированную систему как пустой раздел.

**Приёмка:** нанять/отклонить найм, изменить допустимую цену, провести закупку, показать реальный баланс, закрыть/отменить закрытие при готовых use cases. Ошибки оставляют state согласованным, персонажи автономны. Full city variation не требует другого UI. Если business feature не принята в 1.0, задача переносится, никакой фальшивой кнопки открытия.

## 23. UI-20 — Обучение и итог Demo

**Цель:** новый игрок понимает управление и получает завершённый опыт семи дней.

**Сделать:** использовать существующий tutorial module при наличии, связать шаги с stable element/target IDs и фактическими событиями действий. Шаги: camera, объект, еда/сон, очередь/время, карта, знакомство/работа, покупки/save — по реально доступным возможностям. Skip, replay, contextual help; не зависать при отсутствующей вакансии или target. Highlight/overlay не мешает разрешённой области, корректный focus/input/resize, не подписываться бесконечно на GeometryChanged. Обучение не изменяет баланс, не выполняет действия напрямую. Profile completion state отдельно от save. Demo summary открывается по реальному authoritative clock limit (не UI timer), показывает известные достижения и chronicle highlights, не единый рейтинг; новое прохождение, меню, журнал, full/wishlist links только фактические. Export/Import — по Save contract. Нельзя продолжить время через keyboard или speed buttons после лимита. Full не получает demo limit/modal.

**Приёмка:** пройти обучение на разных валидных seeds, skip/replay; удалить/заменить target во время tutorial без lock; на седьмом дне получить summary с фактическими данными; смена языка и повторное открытие не дублируют итог. Новый мир независим. Экспорт работает только при поддерживаемой совместимости. Не выдавать UI-only counter за защиту лимита.

## 24. UI-21 — Визуальная полировка, производительность и регрессия

**Цель:** довести интегрированные экраны до единого качества релиза.

**Сделать:** провести визуальный аудит всех активных экранов, убрать debug тексты, временные кнопки, orphaned UXML/USS только после проверки references, унифицировать icons/spacing, keyboard focus, hover, disabled/busy/error. Сравнить baseline UI-00 с кадрами UI_DESIGN §18 в том же мире. Профилировать 1/24 NPC, ×1/×10, открытие каталога с фактическим числом поддерживаемых items и стресс fixture (526 items), phone list, смену языка. Проверить GC/VisualElement count/subscriptions после повторных открытий, не ставить обещание 0 GC без измерения. Избегать layout/rebuild на каждый tick, virtualized/recycled views с корректным unbind, ограниченные icon/portrait caches. Оптимизировать подтверждённые hotspots, не менять Gameplay scheduler ради визуального эффекта. Проверить Player build, отключение debug/preview, отсутствие editor-only packages/runtime refs, одинаковые shared assets Demo/Full. Пройти несколько игровых дней, разные seeds и city fixtures. Обновить перечень фактических фич, невыполненных QA и известных ограничений. Не заявлять Steam-ready, если не выполнены внешние требования релиза.

**Приёмка:** все обязательные regression scenarios ниже, screenshots, профилировочный отчёт до/после, реальный Player build при доступности Unity. Проверки по неподдерживаемым Full-фичам отметить Not applicable, а не Passed. При наличии blocker вывести конкретное следующее исправление, а не расширять scope.

## 25. Обязательные регрессионные сценарии

Автоматизировать проверяемые контракты в EditMode, интеграцию Unity/picking/camera/session lifecycle — PlayMode. Визуальные проверки ручные или screenshot harness по существующей инфраструктуре. Не создавать отдельный тестовый фреймворк. Моки допустимы в тестах, но не рабочей сборке. Выбирать тесты по мере интеграции фич.

| ID | Сценарий | Ожидание |
|---|---|---|
| QA-01 | Клик по кнопке HUD | Не выдаёт MoveRequest |
| QA-02 | Клик через свободную область root | Доступное действие мира работает |
| QA-03 | Wheel над scroll list | Список прокручивается, zoom не меняется |
| QA-04 | Drag из UI в мир | Release не выдаёт лишнюю команду |
| QA-05 | Esc при picker/modal/dock | Закрывается ровно один верхний контекст |
| QA-06 | Modal и keyboard shortcut | Мир/камера заблокированы, focus внутри |
| QA-07 | Ручная пауза + Build/Pause | Закрытие режима не снимает ручную паузу |
| QA-08 | ×1/×3/×10 + 24 NPC | HUD не продвигает время, результат по Gameplay |
| QA-09 | Сосед выполняет действие | HUD игрока не показывает чужую очередь |
| QA-10 | Отмена pending/current | Правильный ID и реальный результат |
| QA-11 | Устаревший callback tile | Не отменяет новое действие |
| QA-12 | Target исчез при открытом меню | Без crash; меню закрыто с причиной |
| QA-13 | Slot busy после открытия меню | Команда отвергнута и причина обновлена |
| QA-14 | Контекстное меню у четырёх краёв | Все доступные команды видимы |
| QA-15 | 100 повторных открытий panel | Нет роста subscriptions/elements без причины |
| QA-16 | Новая сессия после старой | Нет старых данных, callbacks, pause owners |
| QA-17 | Смена языка при открытых панелях | Selection/queue/fact IDs прежние |
| QA-18 | 13 языков + pseudo | Keys, параметры, plural, glyphs, fallback корректны |
| QA-19 | 720p при увеличенном UI | Основные controls/back/cancel достижимы |
| QA-20 | 1080p/1440p, 21:9 | Нет перекрытия HUD и лишнего растяжения |
| QA-21 | День/ночь | Текст и значки различимы, не зависят от цвета мира |
| QA-22 | Камера M → lot focus → Back | Герой физически не переместился |
| QA-23 | Visit closed/private place | Reason, без несанкционированного входа |
| QA-24 | Hide walls/map labels | Нет раскрытия чужого интерьера/секретов |
| QA-25 | Demo/Full Willowbrook | Один scene/UI, одинаковая композиция |
| QA-26 | Второй город | Те же UXML/presenters, другие реальные данные |
| QA-27 | Buy/Cancel/Insufficient funds | Нет двойного списания/предметов |
| QA-28 | Cooking reserve/cancel | UI соответствует stock/queue и outcome |
| QA-29 | Move furniture invalid position | Нет изменения имущества и навигационного тупика |
| QA-30 | Sell occupied/rented object | Правильный отказ/ожидание |
| QA-31 | Stale vacancy/offer | Не принимается, historical status виден |
| QA-32 | Invitation accept/decline | Feed/message/calendar согласованы |
| QA-33 | Ledger filter/format | Баланс не меняется от фильтра |
| QA-34 | Unknown relationship/secret | Не попадает в UI без knowledge access |
| QA-35 | Expired story choice/disabled fantasy | Нельзя применить недопустимый выбор |
| QA-36 | Save/load/overwrite/delete | Busy, confirmation, actual result; нет duplicate operation |
| QA-37 | Display resolution timeout | Возвращается предыдущее состояние |
| QA-38 | Tutorial target missing | Skip/alternative, без блокировки ввода |
| QA-39 | Demo limit | Время не продолжается; новый мир независим |
| QA-40 | Catalog/list stress, ×10 | Проверены frame time, GC, recycling; реальные цифры в отчёте |

Для визуальной приёмки обязательно сохранять реальные кадры: главное меню, HUD день/ночь, context menu, карта, inventory, build, phone, настройки, wizard, compact layout и CJK. На каждом кадре указать resolution, locale, edition, scene и task ID. Снимок может быть автоматически снят, но красивый/удобный дизайн принимает человек. Не заменять фактические кадры AI-generated mockups, не использовать screenshot Sims как proof. Для открытых задач писать missing screenshot с причиной.

## 26. Документация, отчёт и постоянные правила для следующих AI-задач

После каждого UI-XX обновить фактическую документацию, не создавать параллельные правила:

| Файл | Изменение |
|---|---|
| AGENTS.md | краткая ссылка на UI_DESIGN/UI_DESIGN_TASKS и обязательный UI DoD |
| Docs/UI_DESIGN.md | только осознанные изменения дизайна/компоновки, не переписывать требования под незаконченный UI |
| Docs/UI_IMPLEMENTATION.md (создать при отсутствии аналога) | реальный UI root, routing, input, pause, presenters, reusable components, текущие экраны, usage examples |
| ARCHITECTURE.md / PROJECT_STRUCTURE.md | действительные paths, asmdefs, lifetime, boundary changes |
| ACTION_SYSTEM.md / SIMULATION.md | лишь изменения контрактов, если необходимы |
| CONTENT_PIPELINE.md | UXML keys, icon bindings, translations, validators |
| TESTING.md | запуск UI tests, screenshots, profiling |
| IMPLEMENTATION_STATUS.md / ROADMAP.md | статус UI-XX и backend dependencies, реальные blockers |
| ARCHITECTURE_DECISIONS.md | выбор style/stack/routing/assets, если изменились принятые решения |

Не создавать ещё один TODO.md для той же очереди. UI_DESIGN_TASKS — функциональная декомпозиция UI, ROADMAP — интеграция в общий порядок разработки. При завершении задачи указать 1) что изменено; 2) какие файлы и старые классы перенесены/заменены; 3) какие Gameplay contracts задействованы; 4) конкретные тесты и их actual results; 5) пути screenshots и настройки, если реально сняты; 6) locale/font/asset changes; 7) known issues/blockers; 8) следующий task ID. Не считать компиляцию доказательством визуального качества. Не фиксировать в документах, что функция реализована, если существует только UXML или CSV.

Постоянное правило: новые экраны используют общий UI shell, компоненты и локализацию; не создают независимый игровой state, duplicate world input, SceneManager calls из меню, hardcoded labels, отдельный HUD для Demo, новую систему событий или прямое изменение денег/потребностей. Всегда проверять разрешения, условия, edition и актуальность в Application. При необходимости изменить правило — сначала обосновать и зафиксировать решение.

## 27. Первое сообщение для Codex (копировать после размещения документов)

> Прочитай AGENTS.md, текущую архитектурную документацию, TASK-000, GDD, FUNCTIONAL_SPEC, LEVEL_DESIGN, LEVEL_DESIGN_TASKS, UI_DESIGN и UI_DESIGN_TASKS. Цель — заменить прототип UI на красивый оригинальный Sims-подобный интерфейс всей игры в UI Toolkit с сохранением Gameplay/Application/Infrastructure/Presentation/Bootstrap. Начни только с UI-00: проверь текущий репозиторий, сцены, UXML/USS, asmdefs, реальный GameFlow, ActionQueue, clock, input, локализацию, состояние TASK-000, тесты и лицензии. Зафиксируй карту миграции и baseline, если Unity доступна. Если TASK-000 завершён и нет блокирующих проблем, выполни UI-01 и UI-02 как отдельные проверяемые подэтапы. После каждого сохраняй компилируемое состояние. Не реализовывай новые игровые системы, не делай параллельный HUD и не заменяй готовые reusable modules. Затем остановись и отчитайся о фактических изменениях, тестах, кадрах и блокерах. Обнови документацию согласно §26. Следующие UI-03–06 будем выполнять отдельно, с визуальной приёмкой. При недоступности Unity честно укажи непроведённые проверки, не придумывай screenshots или результаты.

Ограничение: это технический план, а не проверка актуальной Unity-сборки. Точный UI Toolkit API и существующие модули необходимо сверить в репозитории. Предложенная компоновка, палитра и порядок задач — дизайн-решения; после согласованной корректировки обновить оба документа. Нельзя принимать всю спецификацию как обещание, что все Full/S системы входят в обязательную первую версию.
