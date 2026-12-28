# TASK-000 · A07/T22

13.12.2026 · A07/T22 PASS. Изменения дополняют существующую реализацию удержания резерва из рабочей копии.

- ActionService удерживает группу слотов по ExecutionId до подтверждения визуального выхода. Новому действию того же актёра разрешено зарезервировать другую цель, но тики подхода и подтверждение прибытия ждут выхода. Остальные актёры продолжают работу. CharacterView продолжает визуальный подход после окончания предыдущего клипа.
- PlayMode использует реальный InteractionPrototype и второй персонаж создан существующим CharacterViewFactory. Реальный Submit получает SlotOccupied на кадрах выхода. После выхода новый Submit занимает слот, проходит подход и достигает Perform. Старый callback нового резерва не освобождает.
- Unity recompile PASS. EditMode VisualExit 3/3 PASS. PlayMode InteractionPrototypePlayTests 16/18, целевой тест, пауза на выходе, нормальный цикл сна и закрытие сессии прошли. Два прежних FAIL из Task 027: CharacterViews_CreateThreeActorsAndDestroyingAViewPreservesItsState и OccupiedSlot_IsRejectedWithLocalizedMessage.
- Повторная проверка после LD-002 и UI-01: целевые сценарии A07/T22 прошли. Полный EditMode 623/623, PlayMode 59/70 с теми же 11 падениями, что в baseline UI-00.
- Ручная и standalone-проверки NOT RUN. Для ручного просмотра открыть InteractionPrototype, начать сон, отменить на паузе, возобновить и проверить выход до подхода следующего персонажа.

Прочитаны Docs/README, DOCUMENT_INDEX, Tasks §2.1, ARCHITECTURE (владение сессией), ACTION_SYSTEM §§1–2, 6–7, SIMULATION (время и движение), PROJECT_STRUCTURE §0, SAVE_PERSISTENCE §7, TESTING (T22), PROJECT_STATUS и IMPLEMENTATION_STATUS. Unity CLI: integration-advanced, build-run-test и playmode-verification-loop, Pipeline: build-and-compilation, runtime и editor-lifecycle-and-observability.

# TASK-000 · Возврат в главное меню из игры

13.12.2026 · PASS по целевым тестам. Закрывает остаток A13/T23 (UI выхода из игры) и первую часть «Pause menu» из UI-09 без сохранений.

- Меню паузы UI-02 получило пункт «Главное меню». Нажатие открывает карточку подтверждения (новый маршрут `UiRoute.LeaveConfirm` поверх `Pause`): заголовок `menu.leave_confirm`, кнопки «Нет» (фокус по умолчанию) и «Да». Escape и «Нет» возвращают в меню паузы, фокус возвращается на «Главное меню». «Да» открывает `Loading` и вызывает `SceneNavigator.LoadAsync("MainMenu")`; второе нажатие не запускает вторую загрузку, при ошибке маршрут `Loading` закрывается, сессия и пауза сохраняются.
- `UiShellView` получил `SceneNavigator` и имя сцены меню из `InteractionPrototypeScope` (`_menuSceneName`, по умолчанию `MainMenu`). Сцена выгружается, `InteractionPrototypeScope.OnDestroy` освобождает сессию и роутер, паузы `ui.pause-menu` и `ui.loading` снимаются. Пауза мира принадлежит только меню паузы; ручная пауза HUD сохраняется.
- Сообщение подтверждения не обещает сохранение: Save API нет, текст говорит, что несохранённый прогресс будет потерян. Кнопки «Сохранить», «Загрузить», «Настройки» и «Выход» из UI_DESIGN §14.1 не добавлены, потому что их контрактов ещё нет.
- Новый ключ `menu.leave_confirm` добавлен в `UIStrings.csv` на 13 локалях и уже импортирован в таблицы Localization. Переводы написал агент, ревью владельца не проходили. Остальные тексты берутся из принятых ключей `hud.pause`, `menu.main_menu`, `common.yes`, `common.no`.
- Первый кадр в Unity показал, что селектор `+` в USS не поддерживается и ломает таблицу стилей всего HUD. Он заменён обычным правилом, а проверка помещаемости текста в 13 локалях теперь ловит схлопнутую вёрстку.

PASS: Unity recompile, консоль без ошибок. EditMode `UiRouterLeaveConfirmTests` 5/5, PlayMode `LeaveToMenuPlayTests` 5/5 (в одиночном и полном прогоне). Полный EditMode 631/633: два падения `CityLayoutTests` из-за незавершённых ключей `map.place.*` параллельной работы над картой. Полный PlayMode 72/86: 14 падений не относятся к этой задаче. Десять совпадают с baseline UI-02 (`SharedHudPlayTests` 4, `ContextMenuPlayTests` 2, `InteractionPrototypePlayTests` 2, `NavigationFailurePlayTests` 1, `WorldObjectsPlayTests` 1) и падают также в одиночных прогонах. Ещё четыре падения `UiShellPlayTests` связаны с клавиатурным вводом в полном прогоне, в одиночном прогоне класс проходит 5/5. Кадр подтверждения снят в Game View, в репозиторий не добавлен.

NOT RUN: ручная проверка с физическим вводом и standalone. Для ручной проверки открыть InteractionPrototype, нажать Escape, выбрать «Главное меню», проверить фокус на «Нет», Escape возвращает в паузу, «Да» открывает MainMenu и новая игра стартует с чистой сессией. Шрифты CJK в главном меню не проверялись, в HUD они подключены.

Прочитаны Docs/README, DOCUMENT_INDEX, Tasks (TASK-000, 063, UI-09), UI_DESIGN §14.1 и §16, TaskUI-02_Report, ARCHITECTURE (переходы), IMPLEMENTATION_STATUS, TESTING, PROJECT_STATUS. Unity CLI: playmode-verification-loop.

# TASK-000 · Переключатель семьи (остаток T20)

14.12.2026 · PASS по целевым тестам.

- `HouseholdSwitcherView` (Presentation, entry point `InteractionPrototypeScope`) строит над карточкой героя кнопку для каждого персонажа с `CharacterControl.Player`. Ряд скрыт, пока игроков меньше двух; NPC не показываются. Список перестраивается при регистрации нового персонажа.
- Нажатие вызывает `GameSession.TryControl` и фокусирует камеру на выбранном, выбранная кнопка подсвечена. HUD и контекстное меню реагируют через существующее `ControlledActorChanged`.
- На кнопке первая буква имени или номер для безымянного персонажа, подсказка «Играть за {name}». Новые ключи `hud.control_character` и `hud.household_member` добавлены на 13 локалях и импортированы; переводы агента, без ревью владельца. `LocalizationTests` получили образцы `name` и `number`.

PASS: `HouseholdSwitcherPlayTests` 4/4. Полный EditMode 632/633: падает `LocalizationTests` на `map.address {id}` из параллельной работы над картой (мои ключи проходят). Полный PlayMode 79/90: 11 падений те же, что до задачи (второй актёр в `SharedHudPlayTests`, `ContextMenuPlayTests`, `InteractionPrototypePlayTests`, `NavigationFailurePlayTests`, `WorldObjectsPlayTests`).

NOT RUN: кадр в Game View (Play mode через CLI не запустился), ручная проверка. В сцене прототипа сейчас один игрок, поэтому ряд виден только при добавлении второго игрока. Нет горячих клавиш и постоянного следования камеры.

# TASK-000 · Регрессии PlayMode после Task 027

14.12.2026 · PASS: полный EditMode 638/638, PlayMode 93/93, консоль без ошибок.

- Причина 10 падений: после Task 027 `ActionService.Submit` строит маршрут через `NavMeshTravelRouteProvider` и отказывает с `Unreachable`, если у актёра нет позиции и зарегистрированного mover или у объекта нет точки подхода. Тесты регистрировали дополнительных актёров без вида. Игровой код не менялся, контракт Task 027 сохранён.
- Новый помощник `TestCharacterViews` создаёт вид через существующий `CharacterViewFactory` рядом с игроком. Его используют `SharedHudPlayTests`, `ContextMenuPlayTests`, `WorldObjectsPlayTests` и `OccupiedSlot_IsRejectedWithLocalizedMessage`. Второй объект в `WorldObjectsPlayTests` регистрируется с точкой подхода.
- `CharacterViews_CreateThreeActors…` передавал управление NPC; теперь `actor.c` регистрируется как игрок со счётом, иначе HUD не находит счёт управляемого.
- `FailedReturnToTheMesh…` ждал провала уже начатого действия; при новом контракте недостижимое действие отклоняется при `Submit`, тест проверяет `Unreachable`, отсутствие действия, свободный слот и стоящий mover.
- `Sleep_CancelledMidway…` сравнивал энергию с фиксированным 10 и зависел от длины подхода; теперь сравнивает со значением в момент позы.
- Четыре падения `UiShellPlayTests` в прошлом полном прогоне в этом прогоне не повторились.

Замечания: результат `unity command test status` общий для параллельных сессий; прогон принимался только по своему id и числу тестов. Временная сцена тестов `InitTestScene` после прерванного прогона была закрыта без сохранения, открыт Willowbrook.
