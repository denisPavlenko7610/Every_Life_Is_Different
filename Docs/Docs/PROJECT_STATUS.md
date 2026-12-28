# Статус проекта

Обновлено 28.12.2026. Единственная очередь открытых задач — [`Tasks.md`](../Tasks.md). Детальная готовность систем описана в [`IMPLEMENTATION_STATUS.md`](IMPLEMENTATION_STATUS.md), исторические отчёты и подробный снимок статуса — в [`Docs/Archive`](../Archive/README.md).

## Сводка

- Проект — прототип Unity 7 (`7000.0.0b2`): Gameplay/Application отделены от Unity, основная бытовая симуляция, действия, сохранения и UI Toolkit работают через сессию; границы систем и остаток работ — в `IMPLEMENTATION_STATUS.md`.
- Главное меню и Willowbrook поддерживают создание/продолжение жизни, загрузку сохранений, настройки и выбор языка. Полноценной сюжетной кампании и имён персонажей пока нет.
- `UIStrings.csv` содержит 13 принятых владельцем языков. Предварительные каталоги `Docs/Docs/GameData` — предложения для playtest, не production-данные.
- Unity Editor `7000.0.0b2` отвечает и находится в состоянии `ready`; `unity recompile` завершился успешно (`compilationFailed=false`, 0 ошибок; предупреждения есть). Это проверка компиляции, не Player build или отдельная проверка Console.

## Открытые проверки и блокеры

- **Task 021 — Gate не пройдена.** Обычная `StandaloneWindows64` сборка проходила ранее; в AUD-26 (28.12.2026) прошла релизная сборка, но это не development-сборка для Gate. Игровой день, сценарий A, метрики, сверка `Parameters.csv` и Q06 — `NOT RUN`. Подробности: [`Task021_Report.md`](../Archive/Task021_Report.md).
- **Task 030 — BLOCKED** до PASS Gate 021; после разблокировки нужны семь визуальных и 30 headless игровых дней с метриками.
- **AUD-24 — OPEN:** `VisualPrototype` не включена в `EditorBuildSettings`, ссылок на неё не найдено; удаление сцены и `.meta` ещё не выполнено.
- **AUD-36 — PARTIAL:** городская покупка еды подготовлена в коде; `WillowbrookDressingBuilder` не запускался, сценовая приёмка и тесты не выполнены.
- **Task 046 — PARTIAL** до unknown-vacancy проверки в Task 040; Task 065 ждёт Task 064 (решение владельца принято 24.12.2026). Task 074 и 088 больше не заблокированы: модули Settings и Input есть в `UnityTemplates` (в manifest их ещё нужно добавить), аудио выбирает Opus (решение 23.12.2026).

## HUD · портреты семьи и удобство

- По решению владельца от 28.12.2026: переключение по портретам «за плечом» героя (клик или `N`), текущее действие в очереди, заметные низкие потребности, карта иконкой, «+/−» по настройке. Стиль D44 сохранён.
- У персонажей без имени показываются имена по порядку в семье (`hud.member_name.1–4`, 13 локалей); это только показ, в симуляции и сохранении имени нет.
- Компиляция и Console — PASS (0 ошибок). Play Mode, Willowbrook, 16:9, русский — PASS: три взрослых (добавлены временно), переключение кликом по портрету и клавишей `N`, низкие потребности, очередь.
- `NOT RUN`: EditMode и PlayMode тесты (приостановлены владельцем; ожидания обновлены), остальные 12 локалей, узкий экран и масштаб 125–150 %.
- Все взрослые пока используют один префаб, поэтому лица на портретах одинаковые; разные люди — задачи 106.x и New Life.

## AUD-38 · Комфорт мебели

- Правило `RestBonus`: качество (5 % за уровень выше первого) и комфорт (1 % за 2 пункта), не больше 20 %. Бонус получают только положительные энергия и развлечение в `sleep`, `nap`, `relax`, `read`, `watch_tv`, `play_game`; голод, гигиена и общение не меняются. Из нескольких предметов действия берётся лучший. Жители подчиняются тому же правилу.
- Каталог: карточка показывает «Отдых +N %» (13 локалей). Добавлена «Удобная кровать» (`bed_comfort`, 420); «Простая кровать» получила свою модель Kenney `bedSingle` (импортёр выставил ей масштаб 0.2 в `.meta`, как остальным моделям набора).
- Компиляция и Console — PASS (0 ошибок). Play Mode — PASS: карточки на русском (кадр `Builds/AUD-38/catalogue.png`), сон на простой кровати запускается (`nap.png`), расчёт `energy:+85` даёт 85 и 92.65, одинаково шагом 1 и 10 тиков.
- `NOT RUN`: EditMode (в том числе новые `RestBonusTests`) и PlayMode тесты (приостановлены решением владельца); карточки в остальных 12 локалях; покупка и сон на `bed_comfort` в игре.
- Willowbrook пересобран (`Dress Willowbrook`, с согласия владельца): стартовые кровати в h01 и h02 получили новую модель. Play Mode — PASS: пути по NavMesh ко всем 51 объектам домов полные, сон на кровати h01 идёт, 0 ошибок в Console; кадр — `Builds/AUD-38/nap.png`.

## AUD-34 · Второй жилой дом

- Дом h02 (соседний участок) собирается через тот же `HomePlan` и ту же авторскую планировку, что h01, со своей расцветкой. `HomeBuilding` хранит id жилья; `WillowbrookScope` регистрирует каждый дом со своим счётом, мебелью и запасом еды (в старом сохранении соседский дом добавляется при загрузке).
- Чужой мебелью пользоваться нельзя (`WorldObject.IsForeignTo`, проверка в `ActionChecks`; меню по ней не открывается). Интерьер открывается только для дома управляемого персонажа. Строить можно только в своём доме: режим строительства работает с планом h01.
- Компиляция и Console — PASS (0 ошибок). Проверка в Play Mode — PASS: оба дома зарегистрированы, по 14 объектов; чужая кровать отвечает `Unavailable`; h02 закрыт, а после назначения его домом персонажа открывается; пути по NavMesh ко всем предметам h02 полные; снимок сессии восстанавливается с обоими домами. Кадр — `Builds/AUD-34/two-homes.png`.
- EditMode и PlayMode тесты — `NOT RUN` (приостановлены решением владельца), добавленный `IsForeignTo_RefusesOnlyAnotherResidentsHome` тоже. Загрузка сохранения, сделанного до AUD-34, — `NOT RUN`.

## AUD-21 · Подсказки первого запуска

- Подсказки о камере, выборе предмета и скорости времени сделаны ранее; кадр — `Builds/AUD-21/camera.png`. При закрытии код не менялся и повторно не проверялся.
- «Новый игрок выполняет первое действие без объяснений» — `NOT RUN`: проверки с живым игроком не было.
- AUD-21 закрыта решением владельца от 28.12.2026 без этой проверки.

## AUD-23 · Разделение ActionService и SocialActionHandler

- `ActionService` оставляет lifecycle и применение результата; проверки — `ActionChecks`, снимки — `ActionSnapshots`, индекс исполнений — `ActiveActionSet`, резервы выхода из позы — `VisualExitReservations`.
- `SocialActionHandler` остаётся публичным фасадом; проверки — `SocialActionChecks`, согласие — `SocialAcceptance`, последствия — `SocialOutcomes`, кандидаты NPC — `SocialCandidates`, запросы к отношениям и фактам — `SocialMemory`, `SocialQueries`. Удалён неиспользуемый overload `TryInvitationTick`.
- Публичный API и DTO сохранений не менялись (проверено по коду). Компиляция и Console — PASS (0 ошибок). EditMode (приёмка «весь EditMode») и PlayMode — `NOT RUN`: тесты приостановлены решением владельца; задача закрыта по этому правилу.

## AUD-28 · Документация

- Документная приёмка — PASS: краткая актуальная сводка создана; прежний подробный статус и 33 отчёта сохранены в `Docs/Archive`, файлы не удалялись; document/image links проверены.
- `unity status` — PASS (`ready`); `unity recompile` — PASS (0 ошибок; предупреждения есть).
- Console status/get — PASS: `consoleErrors=0`, `compilationFailed=false`, новых error-записей нет; предупреждения присутствуют. EditMode/PlayMode тесты — `NOT RUN` по решению владельца от 28.12.2026 (для документационной задачи не требовались).
- AUD-28 принята: документная и Console-проверки завершены.

## AUD-32 · Тесты правил показа

- Добавлены EditMode-тесты для `WallSketch`, `FenceSketch`, `SwimMotion`, `HomeGoodsAsset`, `HomeFurnishings`, `WorldInputContext` и `NavMeshTravelRouteProvider`.
- `unity recompile` — PASS после исправления неоднозначного `Object`; 0 ошибок, предупреждения остаются.
- Console status/get — PASS: `consoleErrors=0`, `compilationFailed=false`, новых error-записей нет. EditMode tests — `NOT RUN` по решению владельца от 28.12.2026; это единственный незапущенный acceptance item у non-Gate-задачи.
- AUD-32 принята с тестами `NOT RUN` согласно паузе тестирования владельца.

## AUD-44 · Клавиши времени и слежение за героем

- `WorldInputContext` фиксирует Space и `1`/`2`/`3`; `LiveHudView` применяет их только в Live Mode и без фокуса на UI-контроле. Подсказки кнопок показывают имена клавиш Input System.
- Один клик по портрету фокусирует героя, двойной включает слежение; ручной pan/orbit/zoom, карта и строительство прекращают follow. Контракт отражён в `UI_UX §3` и `UI_DESIGN §3`.
- `unity recompile` — PASS: `compilationFailed=false`, 0 ошибок; предупреждения остаются.
- Console status/get — PASS: `consoleErrors=0`, `compilationFailed=false`, новых error-записей нет.
- PlayMode-тесты для горячих клавиш, фокуса кнопок/текстовых полей, follow и ручного pan — `NOT RUN` по решению владельца от 28.12.2026; это единственные незапущенные acceptance items у non-Gate-задачи.
- `git diff --check` — PASS; только стандартные предупреждения Git о будущей замене LF на CRLF в ранее изменённых файлах. AUD-44 принята с тестами `NOT RUN` по паузе тестирования.

## AUD-68 · Удаление временной тестовой сцены

- Удалены из Git только `Assets/InitTestScened632813f-d3a3-422f-8084-6203f4a67248.unity` и соответствующий `.meta`.
- `git ls-files -- 'Assets/InitTestScene*'` — PASS, совпадений нет; `git check-ignore -v Assets/InitTestScene1.unity` — PASS, правило `/Assets/InitTestScene*` задано в корневом `.gitignore`.
- `.gitignore` не изменялся: нужное правило уже находилось в нём; повторную строку не добавлял. Unity compile/Console и тесты — `NOT RUN`, так как задача ограничена удалением временных файлов и проверками Git.
- AUD-68 принята.

## AUD-26 · Release-настройки редакторных зависимостей

- Из `Standalone` убран постоянный `ENABLE_RUNTIME_PIPELINE_DEV`: из-за него runtime Pipeline компилировался в каждый Player, и ошибка пакета (`CS0246` в `Unity.Pipeline.IlInterpreter`) ломала сборку. `Task021RuntimePipelineBuild` добавляет define сам и возвращает его.
- `EditorToolAssemblyFilter` исключает `MCPForUnity.*` из любого Player, а сборки Pipeline — из релизного. Версии пакетов уже закреплены (`1.2.0`, commit `81542a7`).
- Релизная `StandaloneWindows64` сборка `Builds/AUD-26-release/` — PASS: 0 ошибок, 14 предупреждений, фильтр убрал 3 сборки; в `ScriptingAssemblies.json` и в файлах Player нет Pipeline и MCP. Managed code variant проекта — `Instrumented`, он не менялся.
- Две первые попытки — FAIL: блокировка `ScriptableBuildPipeline.json` при сборке Addressables, затем `CS0246` из-за define.
- `unity recompile` — PASS (0 ошибок). Запуск собранной игры — `NOT RUN`. `EditorToolAssemblyFilterTests` и остальные тесты — `NOT RUN` (пауза тестов).
- Сборка оставила изменения в `Assets/AddressableAssetsData` (`addressables_content_state.bin`, новый `link.xml`) и `preloadedAssets` в `ProjectSettings.asset`.

## AUD-22 · Разделение InteractionHudView

- `InteractionHudView` остался фасадом с прежним публичным API и сериализованными полями; меню — `ContextMenuPresenter` (с `ActionMenuElements`, `ActionMenuTexts`, `KitchenChoiceBuilder`, `MenuChoice`), статус — `ActionStatusPresenter`, уведомления — `NoticePresenter`, кристалл и подсказка над персонажем — `ActorOverlayPresenter`, проекция мир→панель — `WorldPanelProjector`. Поведение не менялось; сцены и префабы не менялись.
- `unity recompile` — PASS (`compilationFailed=false`, `consoleErrors=0`; предупреждения есть).
- Ручная проверка в Play Mode (`Willowbrook`, `script eval`) — PASS: меню открывается и закрывается, выбор действия из меню запускает его и показывает статус, кристалл управляемого героя есть, новых ошибок Console нет. Подтверждение покупки, выбор рецепта, смена языка и hover вручную не проверялись — `NOT RUN`.
- Тесты HUD и меню — `NOT RUN` по паузе тестирования; это незапущенный acceptance item non-Gate-задачи, AUD-22 принята.
