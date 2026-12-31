# Тестирование

Обновлено 27.12.2026 (Task 019 PASS: `Household` 31/31, `KitchenTests` 32/32, `ActionEffectsTests` 12/12; Task 023 A02/T01 PASS; Task 024 PASS; Task 025 PASS в routine-only scope; Task 026 — исторический логический move-контракт, legacy implementation удалена в AUD-12; AUD-12 PASS: Willowbrook home furniture save/load regression; Task 027 целевые acceptance checks PASS после Warp; Task 028 PASS: 604/604 EditMode, CLI 30 дней x10; Task 029 PASS: 606/606 EditMode; Task 044 PASS: 612/612; Task 046 PARTIAL: S02 PASS, vacancy criterion NOT RUN, 617/617 EditMode; UI-08 PASS: 5/5 PlayMode; Task 087 audio acceptance PASS; AUD-13 PASS: `AudioPresentationTests` 22/22, PlayMode audio 7/7; mini item 6 kitchen ActionService flow PASS). Проверкой считается только то, что реально запускалось; остальное — `NOT RUN`.

## Команды

Редактор проекта должен быть открыт (`unity status` показывает `ready`); если Editor занят импортом, подождать.

Всё сразу (компиляция, CSV, EditMode, PlayMode; ненулевой код при любом падении, сводка в `Logs/Preflight/`):

```powershell
.\Tools\Invoke-UnityPreflight.ps1
```

По отдельности:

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

AUD-45 проверяют `SimulationStepperTests` (остановка на точном тике, совпадение с ×1 для игрока и NPC, пауза,
критическая потребность и отмена) и `HudAcceptancePlayTests.UntilEndControlAcceleratesCurrentSleepAndRestoresSpeedOnCancel`.

| Набор | Сборка | Путь | Что проверяет |
|---|---|---|---|
| EditMode | `LifeSim.EditModeTests` | `Assets/_Project/Tests/EditMode` | чистые правила без сцены: часы, потребности, действия, очередь, эффекты, экономика, кухня, каталог, локализация, сессия, persistence, архитектура сборок |
| GameData CSV и asset bindings | `LifeSim.EditModeTests` | `Assets/_Project/Tests/EditMode/CsvTableTests.cs`, `AssetIntegrityTests.cs` | BOM и quoting CSV, multiline-поля, структурные ошибки, необязательные колонки; GUID-ссылки prefab-ов и ассетов |
| PlayMode | `LifeSim.PlayModeTests` | `Assets/_Project/Tests/PlayMode` | сцена `InteractionPrototype`: клик-перемещение, действия, меню, HUD, пауза и скорость; переходы игра → меню → игра (`SessionLifecyclePlayTests`) |

AUD-36 (27.12.2026, PARTIAL): EditMode-кейсы `KitchenTests` и `KitchenMenuTests` написаны/обновлены для покупки у прилавка в холодильник дома, отказа при чужом/отсутствующем холодильнике и атомарного lifecycle; они не запускались. Сценовая PlayMode-приёмка прилавка и цепочки покупки в Willowbrook — `NOT RUN`, пока не выполнен `WillowbrookDressingBuilder`.

Общие фикстуры: `ActionTestWorld` (каталог, реестр персонажей). Тесты строят маленький мир целиком (реальные `CharacterRegistry`, `ActionService`, `Ledger`), а не моки.

Live HUD проверяют `LiveHudPlayTests` в InteractionPrototype и `GameSessionTests.RunnerUsesOneClockWithOneOrTwentyFourNpcs` в EditMode. Кадры и ручная проверка описаны в [отчёте UI-03](../Archive/TaskUI-03_Report.md).

Очередь действий проверяют `ActionQueueTests` и `ActionQueueHudPlayTests`. Результаты и кадры в [отчёте UI-04](../Archive/TaskUI-04_Report.md).

Контекстное меню проверяют `ContextMenuPlayTests` и `ScreenAnchorTests`: края экрана, обновление доступности, удаление цели, следование за камерой и кольцо героя. Подробности в [отчёте UI-05](../Archive/TaskUI-05_Report.md).

Уведомления проверяют `NoticeQueueTests` и `NotificationPlayTests`: лимит видимых, группировка, один показ на факт, реальное время на паузе и очистка при смене персонажа. Подробности в [отчёте UI-06](../Archive/TaskUI-06_Report.md).

Настройки проверяют `SettingsStorageTests` и `SettingsPlayTests`: хранение языка, маршрут паузы и Esc, смена языка без перезагрузки и после неё, откат дисплея по реальному времени, масштаб UI, уменьшение анимации и фильтр уведомлений. Подробности в [отчёте UI-07](../Archive/TaskUI-07_Report.md).

Audio presentation (Task 087) проверяют `AudioPresentationTests` (Mixer groups, mute/dB mapping, music daypart и cooldown ×1/×3/×10), `AudioPresentationPlayTests` (playlist crossfade, loop owner/pause) и audio lifecycle checks в `InteractionPrototypePlayTests` (cancel, restore loop without jingle); `SettingsPlayTests.AudioSlidersSetIndependentMixerGroupsAndMasterCanMute` проверяет независимые шины. Целевые результаты: EditMode 20/20, PlayMode 6/6; полный PlayMode 124/124. Полный EditMode 690/693 с тремя failures в `SharedModularWorldKitTests` (metric, Sushi registry, prefab overwrite guard), не в аудио. Initial scene cues подключены в AUD-13; ручное прослушивание — NOT RUN (Editor Mute Audio), broader content и standalone build остаются за Task 088.

AUD-13 (27.12.2026): `AudioPresentationTests` 22/22 PASS — definitions, routing, clips, wiring сцен, слышимость `read` с домашней камеры, слой и `Rigidbody` зоны. PlayMode 7/7 PASS: `AudioPresentationPlayTests` 3/3 и `WillowbrookAudioPlayTests` 4/4 (настоящий клик мышью в меню и HUD, начало и конец `read`, вход и выход из зоны рынка). `SettingsPlayTests` 7/7, `WillowbrookHomePlayTests` 10/10 PASS. Прежний FAIL клика был ошибкой теста: у синтетического `ClickEvent` не был задан `target`. Уровни на слушателе с домашней камеры (37 м), снятые разовым замером, пик / RMS в dBFS: клик −19,5 / −55, начало чтения −14,6 / −41, конец −15,4 / −42, рынок −21,4 / −37; при громкости SFX 0 чтение −97 / −128. Полные EditMode/PlayMode и прослушивание человеком — NOT RUN.

AUD-14 (27.12.2026): `HouseholdAnimationAssetsTests` 16/16 и `PoseMotionTests` 16/16 PASS — кости пальцев по всему клипу выше столешницы у женщины и мужчины, таз на сиденье, рука доходит до рта, шаг к столешнице и обратно. PlayMode PASS: `InteractionPrototypePlayTests` 26/26, `WillowbrookHomePlayTests` 10/10 (новая проверка: на диване, кровати и за компьютером человек не стоит), `WillowbrookSavePlayTests` 11/11, `CharacterClipPlayerPlayTests` 5/5. Полные наборы — NOT RUN.

Presentation VFX (Task 089, AUD-51) проверяют `ActionVfxPresenterTests` (action→cue mappings, текстура и прозрачность каждого префаба, место воды у раковин; после AUD-51 NOT RUN), menu highlight/material/close и PlayMode cancel/reduced-motion/disable cleanup в `InteractionPrototypePlayTests`; полный PlayMode 124/124. Полный EditMode 690/693 имеет три failures в `SharedModularWorldKitTests`, не в VFX. Ручная оценка кадра/камеры и standalone build — NOT RUN.

Карту Willowbrook проверяют пять `WillowbrookMapPlayTests`: 17 реальных lot IDs, фильтры, поиск по локализованным местам и известным жильцам, стабильность ID при `en → de`, screen-safe bounds и отсутствие пересечений между маркерами/заголовком/панелью времени/карточкой выбранного участка. Широкая проекция проверяется с `Camera.aspect = 21:9` при текущем Game View layout; capture `2560×1440` и ограничение проверки нативного aspect описаны в [отчёте UI-08](../Archive/TaskUI-08_Report.md).

Покупку, готовку и еду через общий `ActionService` (mini item 6) проверяют `KitchenTests` (29/29: отмена без списания, покупка на commit, cooking/take/eat, JSON active/queue snapshot и stale arrival), `ActionTravelTests` (3/3), `SavePersistenceTests` (20/20), NPC cooking save/load test (1/1) и `InteractionPrototypePlayTests.PurchaseAction_IsRegisteredAndValidatesThroughThePrototypeSession` (1/1). Полный EditMode: 693/696; три отказа `SharedModularWorldKitTests` про metric scale, Sushi registry и generated prefab guard. Финальный полный PlayMode: 125/125. Три Console error entries вызваны негативными сценариями тестов: два перехода на намеренно отсутствующую сцену (`LeaveToMenuPlayTests`, сообщения игнорируются тестом) и ожидаемый отказ возврата на NavMesh (`NavigationFailurePlayTests`, `LogAssert.Expect`); `compilationFailed=false`. Ручная покупка через UI, выбор товара/количества и standalone build — NOT RUN.

Task 019 PASS (19.12.2026): `Household` targeted run 31/31 (demo availability, labels in 13 locales, household execution/refusal/cancel-repeat, Humanoid clips, pose mapping and private-action visibility), `KitchenTests` 32/32 (food and dish flows), `ActionEffectsTests` 12/12. Полный suite и ручная визуальная оценка NOT RUN.

Task 021 (19.12.2026): embedded Pipeline удалён; manifest/lockfile разрешают registry `1.2.0`. Стандартный `StandaloneWindows64` build PASS (`build_db21b970b1a3`, 0 ошибок, 10 предупреждений). Повторная Development + Runtime Pipeline enabled + `ManagedCodeVariant.Instrumented` build FAIL (`build_2dfd8e029145`): 55 Player compile errors в `IlInterpreter` (`UnityPipeline`/`System.Reflection.Metadata` не найдены), Addressables `SBP ErrorError` downstream. Временные настройки восстановлены; `ProjectSettings.asset` без diff, Runtime Pipeline выключен, defines пусты, variant `Release`; Editor `compiling=false`, `compilationFailed=false`, `consoleErrors=0`. Игровой день, scenario A, замеры/сверка `Parameters.csv` и Q06 — NOT RUN; Gate не пройдена.

Task 025 (19.12.2026): полный EditMode `736/736 PASS`, включая `NpcRoutineScheduleTests` (7-дневная acceptance: ночной сон, 2–3 приёма пищи и один душ ежедневно), critical autonomy interruption, player-action guard, same-command lifecycle и obligation/travel scoring. Последний полный PlayMode `121/127 FAIL`: шесть failures в UI shell/queue interaction; `Sleep_CancelledMidwayKeepsOnlyReceivedEnergy` проходит отдельно `1/1`. Headless routine fixture использует deterministic straight-line route proxy; ручная проверка и visual/NavMesh NPC — NOT RUN. Реализован routine-only scope: windows и параметры остаются prototype defaults; social promises из GDD §6.3 и персональные templates не входят в эту задачу.

Task 026 (19.12.2026): исторический полный EditMode `736/736 PASS`, `FurnitureMoveTests` `7/7`; тогда были проверены reservation guards, stable instance identity, queued intent и registry/action snapshot. Полный PlayMode `121/127 FAIL` (те же шесть UI shell/queue interaction failures); целевой sleep-cancel test `1/1 PASS`. Legacy move model и тесты удалены в AUD-12. Текущий контракт: мебель сохраняется частью `HomePlan` snapshot (schema 7), проверяется ниже; scene-transform/UI Build & Buy остаются NOT RUN.

AUD-12 (27.12.2026): `HomePlan` уже содержит перестановку мебели, поэтому schema migration не нужна. `WillowbrookSavePlayTests.LeavingAndContinuingRestoresTheSameLife` проверяет перемещённый стол, его поворот и предмет на столе после выхода в меню и Continue; `WorldPositionTests` сохраняет проверку координат, дистанции и `Lerp` вне legacy fixture.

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
| T23 (UI выхода из игры) | PASS (EditMode + PlayMode): «Главное меню» в меню паузы спрашивает подтверждение (фокус на «Нет», Escape и «Нет» возвращают в паузу), «Да» грузит `MainMenu` один раз при двойном нажатии и освобождает сессию; сбой загрузки возвращает к подтверждению без потери сессии; текст из `TextService` во всех 13 локалях помещается в карточку; паузу снимает только свой владелец | `UiRouterLeaveConfirmTests` (5), `LeaveToMenuPlayTests` (5) |
| T19 | PASS (EditMode + PlayMode): два объекта одного определения имеют независимые слоты, повтор экземпляра или слота диагностируется и ничего не меняет, удаление объекта отменяет только его исполнения | `WorldObjectTests`, `WorldObjectsPlayTests` |
| T18 | PASS (EditMode + PlayMode): черновик, чужой edition, неизвестный обработчик и нулевая длительность не стартуют ни прямым вызовом, ни из очереди, ни из автономии; меню отключает пункт тем же контрактом; кухня не берёт склад под черновой рецепт | `ContentAvailabilityTests`, `KitchenTests.Cook_RefusesDraftRecipesBeforeTouchingTheStock`, `ActionAvailabilityTests`, PlayMode `WorldObjectsPlayTests` |
| T27 | PASS: повторный импорт не меняет и не теряет строки, статусы сохраняются, неактивность черновых строк проверена по реальному каталогу, `GD050`/`GD051` диагностируют статус и обработчик | `ContentAvailabilityTests.RealCatalog_*`, `GameDataValidatorTests` |
| T20 | PASS (EditMode + PlayMode): игрок, второй игрок и два NPC в одной сессии; управлять можно только персонажем с `CharacterControl.Player`, смена публикуется один раз; HUD и статус действия показывают только управляемого, чужие отказы, потребности и тосты их не меняют, при смене персонажа деньги, потребности и статус перерисовываются без ложного тоста; неуправляемый визуальный исполнитель игнорирует клики; выключенные и уничтоженные представления не останавливают мир | `GameSessionTests` (`Control_*`, `World_*`), PlayMode `SharedHudPlayTests` (6; проверено мутацией: без фильтра по актёру падают 2 теста) |
| T20 (переключатель семьи) | PASS (PlayMode): ряд кнопок скрыт при одном игроке и не показывает NPC; выбор передаёт управление и перерисовывает HUD; затемнение паузы перекрывает кнопки; подсказки из `TextService` во всех 13 локалях | `HouseholdSwitcherPlayTests` (4) |
| T26 | PASS (EditMode, статическая проверка текста сериализации): в `Assets/_Project` нет компонентов без скрипта и скриптов без загружаемого класса, нет ссылок по GUID на отсутствующие ассеты (сцены, префабы, ассеты, материалы, контроллеры, UXML/USS), нет локальных `fileID` без объекта в файле; сканеры проверены на синтетических дефектах. НЕ ПОКРЫТО: сброс authoring-полей без битой ссылки (частично ловят PlayMode-тесты сцены), `SerializeReference` (в проекте не используется), запеченный NavMesh (бинарный, ссылок не несёт) | `AssetIntegrityTests` (5) |
| Task 020 | PASS (EditMode): canonical JSON roundtrip, 100 циклов, продолжение действия без повторных эффектов, сохранённый ledger ID, активная готовка/резерв, paused load, повреждённый main → `.bak`, отказ записи/замены, реальный Windows `File.Replace`, несовместимая версия, bounded read, path traversal и миграция v0→v1 | `SavePersistenceTests` (8); полный EditMode 555/555 |
| AUD-11 | PASS (EditMode + PlayMode): выход и продолжение дают тот же снимок, загрузка из паузы, сон и построенная комната после загрузки, битый файл → предыдущая запись или ошибка, чужая версия, отказ автосохранения, тексты на 13 языках | `WillowbrookSavePlayTests` (11), `SavePersistenceTests`, `TownVisitsTests`; тест удаляет только созданные им слоты |
| Task 023 (A02, T01) | PASS: Unity EditMode 83/83 и PlayMode 16/16; общий lifecycle player/autonomy, cleanup резерваций, commit revalidation, snapshots и равные результаты при паузе/×1/×10 | `InteractionCoreTests`, `ActionQueueTests`, `SimulationStepperTests`, `SavePersistenceTests`, `InteractionPrototypePlayTests`, `NavigationFailurePlayTests` |
| Task 024 | PASS (EditMode + PlayMode): shift deadline, доступ/слоты/деньги, близкие seeded candidates, hysteresis, food chain, отмена и JSON save/load recipe run + utility breakdown | `NpcUtilityPlannerTests` (11), `ActionQueueTests`, `GameSessionTests`, `SavePersistenceTests`, `InteractionPrototypePlayTests` (13) |
| Task 026 (исторический) | PASS по логическому move-контракту в исходной реализации; legacy `FurnitureMoveService` и модель удалены в AUD-12. Scene transform/UI — NOT RUN | Исторические `FurnitureMoveTests` 7/7; текущий home furniture save/load roundtrip — PlayMode `WillowbrookSavePlayTests.LeavingAndContinuingRestoresTheSameLife` |
| Task 027 | PASS (целевые acceptance checks): действие проходит route ticks и завершается, logical position/progress сохраняются, AI учитывает travel-time, view rebind сохраняет anchor/progress; recompile PASS и Console errors 0. Расширенный fixture — 16/18: `CharacterViews_CreateThreeActorsAndDestroyingAViewPreservesItsState` пытается контролировать NPC (по контракту разрешён только Player), `OccupiedSlot_IsRejectedWithLocalizedMessage` запускает ActorB без mover/route. Ручная визуальная проверка NOT RUN | `ActionTravelTests` 3/3, `NpcUtilityPlannerTests.Choose_IncludesNavMeshTravelTicksInCandidateTimeCost` 1/1, `SavePersistenceTests.SaveLoad_PreservesActiveTravelRouteAndLogicalPosition` 1/1, PlayMode `CharacterViewCreatedDuringAction_RestoresAnchorAndProgress` |
| Task 028 | PASS: одинаковый seed/config даёт одинаковые canonical initial/final fingerprints; x1 и x10 дают одинаковый final state; 30 дней проходят. CLI smoke отчёт содержит версии, trace, metrics, failures и throughput; маршрутная модель `straight-line` не заменяет NavMesh/PlayMode. Полный EditMode 604/604; visual check и G02 (100 seed) NOT RUN | `HeadlessSimulationRunnerTests` (4), CLI `simulation run_headless` через `Tools/Headless/SmokeScenario.json` |
| Task 029 | PASS: только read-only EditorWindow; `ActionServiceDebugHistoryTests` 2/2 проверяют active stage/progress, last success, rejection reason и terminal `Unreachable`; live probe подтвердил `UnknownAction` без active execution/effect; полный EditMode 606/606. Live NPC/utility и Player build NOT RUN; цветовой фон capture не совпал с computed USS | `ActionServiceDebugHistoryTests`, `SimulationDebuggerWindow` capture в `Temp/Task029-Npc-Final-5.png` |
| Task 044 | PASS acceptance: S01, unknown-vs-neutral, clamped metrics, 60-tick repeat attenuation/reset, directional save/load и migration v2→v3. Статусы сосед/коллега/друг отложены до causal event graph Task 047; Agreement remains separate | `RelationshipServiceTests` (4), `SavePersistenceTests` (18); полный EditMode 612/612 |
| Task 046 | PARTIAL по D39: S02 private conversation privacy PASS; participation/observation/direct message/conversation/public-news channels, reliability/shareability, memory decay и schema v4 roundtrip PASS. Unknown-vacancy selection — NOT RUN до Task 040 | `KnowledgeServiceTests` (3), `SavePersistenceTests` (20), полный EditMode 617/617 |
| T21 | PASS (PlayMode): цель на другом острове и вне меша отказывается без движения и без ложного `Arrived`, потеря агента или меша на ходу не даёт прибытия, `Resume` вне меша возвращает `false` и обнуляет достижимость; на сцене недостижимая точка подхода даёт `Failed(Unreachable)`, свободный слот и тост, провал возврата на меш логируется, персонаж не «ходит» и следующее действие отказывает | `CharacterMoverPlayTests` (10, синтетический NavMesh из двух островов), `NavigationFailurePlayTests` (3) |
| T22 | PASS (целевой PlayMode): пауза сохраняет позу и резерв; второй актёр получает SlotOccupied до конца выхода и вступает в Perform после получения слота; stale callback не освобождает новый резерв. EditMode: естественное завершение, замена, повторный callback. | [Task000_Report.md](../Archive/Task000_Report.md) |
| T24 | PASS частично: `TextService` (формат, плюрализация, fallback); меню и HUD используют один язык, тексты меню есть во всех 13 локалях | `LocalizationTests`, `SessionLifecyclePlayTests` (`MenuText_…`, `Language_…`) |
| T25 | PASS (EditMode) | `ArchitectureTests` |

LD-002: EditMode CityLayoutTests 3/3 PASS, повторный экспорт Willowbrook сохранён с прежним GUID. UI-01: LiveHudPlayTests 9/9 и SessionLifecyclePlayTests 5/5 PASS, 720p/1440p проверены в Unity. Полный прогон 13.12.2026: EditMode 623/623, PlayMode 59/70, 11 падений из baseline UI-00. [Отчёт UI-01](../Archive/TaskUI-01_Report.md).

LD-003: WillowbrookGrayboxPlayTests 1/1 PASS, 22 входа и полные маршруты к парку. UI-02: UiRouterTests 2/2, UiShellPlayTests 5/5 PASS. Полный прогон Unity: EditMode 625/625 PASS, PlayMode 66/76. Все 10 падений уже были в исходном baseline. См. [LD-003](../Archive/TaskLD-003_Report.md) и [UI-02](../Archive/TaskUI-02_Report.md).

## Ручная проверка (NOT RUN, нужен владелец)

Сцена `Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity`: войти в Play, кликом переместить персонажа, запустить и отменить «Сесть», «Спать», «Достать еду», проверить очередь потребностей и HUD, занять кровать вторым персонажем (только тестами), поставить паузу и сменить скорость. Кнопку «Новая жизнь» в главном меню кликом не проверяли (NOT RUN): переход проверен тестами через `SceneNavigator`. Внутриигрового возврата в меню нет.

## Ограничения среды

- Редактор может быть общим с другой сессией: `unity command test status` показывает последний запуск, и чужой запуск подменяет результат. Проверяйте `fullName` в результатах и при расхождении повторяйте запуск.
- Соседние проекты Unity 7 с теми же `UnityTemplates` (локальные пакеты) и `RD.DependencyInjection` (junction) переписывают общие `*.gen.csproj`, и Editor перекомпилирует сборки (AUD-05). Во время прогона это безопасно только при настройке из следующего пункта; между прогонами дождаться `unity status --until-ready`. Запасное средство — `Tools/Link-PrivateModules.ps1`: при закрытом Editor переводит `RD.DependencyInjection` на собственный клон в `.modules/`.
- Во время PlayMode-прогона настройка Editor «Script Changes While Playing» должна быть «Recompile After Finished Playing»: это локальная настройка компьютера, Test Framework сам перезагрузку в PlayMode не блокирует.
- Консоль Editor содержит предупреждения сторонних пакетов (CFXR, Dynamic Weather, пакеты Unity); ошибки проекта проверять через `unity command console status` (`groundTruth.consoleErrors`).
- Мышиные клики и визуальная проверка — вручную.
- Кадры Willowbrook снимать после входа через `MainMenu`. При повторном Play прямо из сцены города Editor 7000.0.0b2 даёт `RenderSettings.ambientProbe` в π раз меньше (красный 0,357 вместо 1,123), и картинка темнее, чем при загрузке сцены в игре.

TASK-000, 14.12.2026: после Task 027 `Submit` строит NavMesh-маршрут, поэтому дополнительный актёр в PlayMode-тесте создаётся через `TestCharacterViews.SpawnNearPlayer` (вид и mover на NavMesh), а объект, зарегистрированный тестом, получает точку подхода. Полный прогон: EditMode 638/638, PlayMode 93/93.
