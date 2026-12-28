# UI-00 · Аудит интерфейса и визуальный baseline

13.12.2026 · Независимый аудит и baseline выполнены. Зависимость A07/T22 закрыта по Task000_Report.

## Действующий интерфейс

| Сцена и слой                                      | Источник и точки входа                                                                                                                                                                                                                                                                                                    |
|---------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `MainMenu`, включена в Build Settings             | Один UIDocument. `MainMenuScope` передаёт `TextService` в `MainMenuBootstrap`. Тот создаёт `RD.Menus.MenuView` через `MenuAssets`. «Новая жизнь» вызывает `SceneNavigator.LoadAsync("InteractionPrototype")`; повтор блокируется до завершения перехода. «Выход» вызывает `Application.Quit` на поддерживаемой платформе. |
| `InteractionPrototype`, включена в Build Settings | Один HUD UIDocument с `UI/Screens/InteractionPrototype/Hud.uxml`, `Hud.uss`, `HudPanelSettings.asset` (Scale With Screen Size, 1920×1080, Match 0.5). `LiveHudView` и `InteractionHudView` обслуживают разные элементы одного дерева.                                                                                     |
| `VisualPrototype`, вне Build Settings             | Отдельный арт-срез. Игровой HUD проверялся в `InteractionPrototype`.                                                                                                                                                                                                                                                      |
| `SimulationDebuggerWindow`                        | Отдельные UXML/USS и EditorWindow в `LifeSim.Editor`. Отладчик не входит в runtime HUD.                                                                                                                                                                                                                                   |
| Сборки                                            | `LifeSim.Gameplay` и `LifeSim.Application` без Unity. `LifeSim.Presentation` использует их API и `RD.Menus`. `LifeSim.Infrastructure` читает String Tables и PlayerPrefs. `LifeSim.Bootstrap` связывает компоненты через VContainer и управляет временем жизни сессии.                                                    |

## Значения HUD и команды

| Элемент                                   | Откуда приходит состояние / куда уходит команда                                                                                                                                                                                                                                                                                                        |
|-------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| День, день недели, время, фаза            | `GameSession.Runner.Clock.Now`; `GameCalendar` задаёт календарь и фазу. HUD выводит `Day + 1`, форматирует через `TextService`, обновляет по `Tick`.                                                                                                                                                                                                   |
| Баланс                                    | `GameSession.ControlledActorId → CharacterRegistry → AccountId → Ledger.BalanceOf`. Форматированная сумма в валюте формата локали. Команды финансов у этой подписи нет.                                                                                                                                                                                |
| Сытость, энергия, гигиена, общение, досуг | `CharacterRegistry.Get(ControlledActorId).Needs`: `PointsOf` для заполнения и округлённого числа, `LevelOf` для цвета и «!»/«!!». Переход в Critical показывает один локализованный тост.                                                                                                                                                              |
| Пауза, ×1/×3/×10                          | Отображаются `Clock.IsPaused` и `Clock.Speed`. Пауза вызывает `RequestPause` или `ReleasePause("hud.pause")`. Скорости напрямую вызывают `Clock.SetSpeed` и снимают только `hud.pause`. Общий слой команд интерфейса ещё предстоит выделить в UI-02/03.                                                                                                |
| Текущее действие, прогресс и отмена       | `ActionService.ExecutionChanged` и `CurrentOf(ControlledActorId)`; `PerformProgress` у текущего исполнения. При завершении статус скрывается, типизированный отказ передаётся в `ActionMessages` и `TextService`. Cancel идёт через `InteractionController` в `ActionQueueService.CancelCurrent`. Список pending, reorder и очередь в HUD отсутствуют. |
| Контекстное меню                          | `InteractionPoint` задаёт цель и варианты, `InteractionController.AvailabilityOf` проверяет их для управляемого персонажа, UI показывает длительность из каталога и локализованные причины отказа. Выбор отправляет `ActionCommand` в `ActionQueueService.ReplaceCurrent`, где команда проверяется повторно.                                           |
| Клик по миру и Esc                        | `WorldPointerInput.Update` опрашивает `Mouse.current` / `Keyboard.current`. После проверки UI Toolkit raycast ищет `InteractionPoint`; по плоскости клик вызывает `RequestMove` (отмена текущего действия и команда существующему mover). Esc закрывает контекст. Камера отдельно опрашивает устройства и использует тот же `IPointerBlocker`.         |

## Локализация и ресурсы

- `GameDataLocalizationImporter` формирует план импорта. В рантайме `UnityStringTableReader` читает `LifeSimStrings` и
  отдаёт таблицы `TextService`. `LanguagePreference` хранит выбранную локаль вне мира, в PlayerPrefs. Режим Development
  может подставлять английский или маркер ключа, release показывает пустое значение при пропуске.
- `GameData/Texts/UIStrings.csv`: 358 уникальных ключей, 13 языковых столбцов, 0 пустых переводов. Эта проверка касается
  исходного CSV. Покрытие всех ключей, реально запрашиваемых в Unity String Tables, требует отдельной сверки. Новые
  строки для аудита не вводились.
- HUD использует Nunito Regular и переключает шрифт по `.lang-ja/.lang-ko/.lang-zh_cn/.lang-zh_tw` на соответствующий
  Noto Sans CJK. Проверка по карте символов импортированных OTF: для японского 481, корейского 356, упрощённого
  китайского 505, традиционного китайского 516 уникальных непробельных символов соответствующего столбца, везде 0
  пропусков. Визуальная проверка CJK во всех экранах остаётся NOT RUN. Лицензии шрифтов SIL OFL лежат рядом с файлами.
- Для UI-01 доступны импортированные Kenney UI Pack и Input Prompts (локальные лицензии CC0); аудит ассетов также
  фиксирует Phosphor Icons (MIT). HUD сейчас рисует управляющие кнопки текстовыми символами, единого семантического
  реестра иконок нет. `II`, `×1`, `×3`, `×10` фиксированы, tooltips локализованы.

## Карта миграции

| Этап     | Что сохранить и какую проблему устранить                                                                                                                                                                                                                                                                            |
|----------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| UI-01    | Взять существующий HUD PanelSettings за baseline. Вынести общий стиль из prototype USS, сверить меню `RD.Menus` с общей типографикой, шкалой и keyboard focus. Перенести существующую привязку CJK в общую политику.                                                                                                |
| UI-02    | Один владелец маршрутов и input context поверх существующих `SceneNavigator`, `GameSession`, `IPointerBlocker`. Текущий blocker выбирает элемент одного UIDocument после перевода координат и инверсии Y. Проверить несколько панелей, modal/focus, wheel, drag release и независимость pause owners.               |
| UI-03    | Сохранить реальные контролируемый актёр, clock, ledger и needs. `LiveHudView.Update` опрашивает состояние и меняет подписи по значению, строки потребностей создаёт при `OnEnable`. При переносе оставить один HUD, отделить команды к часам от представления.                                                      |
| UI-04–06 | Подключить pending и execution IDs к существующему `ActionQueueService`. Оставить повторную проверку команды и типизированные ошибки. Локализация открытого контекста и текущего статуса требует проверки: обработчик языка в `InteractionHudView` сразу обновляет только Cancel.                                   |
| UI-02/07 | Чистить подписки на границе включения и выключения. Сейчас повторный `Construct` сначала отписывается, подписки на state/text живут до `OnDestroy`, а кнопки отписываются в `OnDisable`. Дубли на повторном Construct по чтению кода не обнаружены. Проверить disable/re-enable и смену локали при открытом экране. |
| UI-08/09 | Карта ждёт реальные участки и входы из LD. Главное меню пока содержит New life и Quit; Continue, Load, внутриигровой Pause Menu и маршруты сохранений требуют интеграции.                                                                                                                                           |

## Проверка baseline

| Кадр         | 1920×1080                              | 1280×720                              |
|--------------|----------------------------------------|---------------------------------------|
| Главное меню | [PNG](../Docs/Evidence/UI-00/menu-1080.png)    | [PNG](../Docs/Evidence/UI-00/menu-720.png)    |
| HUD, утро    | [PNG](../Docs/Evidence/UI-00/day-1080.png)     | [PNG](../Docs/Evidence/UI-00/day-720.png)     |
| Меню кровати | [PNG](../Docs/Evidence/UI-00/context-1080.png) | [PNG](../Docs/Evidence/UI-00/context-720.png) |
| HUD, ночь    | [PNG](../Docs/Evidence/UI-00/night-1080.png)   | [PNG](../Docs/Evidence/UI-00/night-720.png)   |

PASS — восемь экранных захватов с работающего Unity Game View при переключении фактического разрешения. Меню кровати
открыто через `InteractionController.OpenMenu`, время ночного кадра выставлено в памяти тестовой сессии на 22:00. В
английском baseline на обоих размерах видны все пять строк потребностей и четыре кнопки времени. Баланс и время
находятся сверху слева, потребности снизу слева, портрета нет. Подпись меняется с Morning на Night, видимого перехода
освещения в этой сцене нет.

NOT RUN — standalone, frame time и allocations, ручное управление мышью/клавиатурой и визуальная приёмка расширенного
набора локалей. Для ручной проверки открыть `MainMenu`, нажать New life, открыть меню кровати и сверить HUD/контекст с
кадрами на обоих разрешениях. Кадры служат исходной точкой для UI-01.

Прочитано: `Docs/README.md`, `DOCUMENT_INDEX`, `Tasks` §§1, 2.1, 20, 23 (UI-00–UI-03), `UI_DESIGN` §§2.2, 3, 4, 6.1,
15–18, `UI_UX` (экранные контракты), `ARCHITECTURE` (слои/сессия), `ACTION_SYSTEM` §§1–2, `CONTENT_PIPELINE` §7,
`TESTING` (матрица TASK-000), `PROJECT_STATUS`, `AssetAudit_001` §§2–3. Справка Unity CLI: `integration-advanced.md`
(Editor commands), `playmode-verification-loop.md`; Pipeline: `scripts.md`, `scenes.md`, `capture.md`,
`editor-lifecycle-and-observability.md`, `runtime.md`, `wait.md`, `build-and-compilation.md` (использованные команды).