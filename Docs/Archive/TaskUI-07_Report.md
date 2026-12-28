# UI-07 · Настройки, локализация и доступность

14.12.2026 · Unity 7 `7000.0.0a23`.

- Один экран настроек для главного меню и паузы. Разметка `UI/Screens/Settings/Settings.uxml` подключена шаблоном в `MainMenu.uxml` и `Hud.uxml`. Модель и привязка — `RD.Menus` из UnityTemplates (`SettingsPage` + `SettingsPageView.BindAuthored`), отдельного фреймворка настроек нет. Стиль: карточка 24px, вкладки-пилюли слева, строки на светлом фоне, свои дропдауны, флажки и слайдер; при Apply/Revert/Defaults/Back снизу.
- Разделы показывают только то, что реально есть:
  - «Графика»: режим окна (полноэкранный режим только на Windows), разрешение из `Screen.resolutions` плюс текущее, вертикальная синхронизация, ограничение FPS (30/60/120/без ограничений);
  - «Звук»: общая громкость через `AudioListener.volume`. AudioMixer в проекте нет, отдельных шин музыки и эффектов не показываю;
  - «Интерфейс»: язык (13 локалей самоназваниями), масштаб UI ×1/×1.25/×1.5, уменьшение анимации, уведомления о завершённых действиях.
  - Управления (rebinding) и автономии героя нет: в проекте нет сервиса переназначения клавиш, а `Application` не даёт настройку автономии игрока. Пустых или фальшивых строк не добавлял.
- Хранение: тот же язык `lifesim.language` через существующий `LanguagePreference`, второго профиля языка нет. `SettingsKeyValueStore` (Infrastructure) отдаёт строку языка в `LanguagePreference`, остальные строки — в `PlayerPrefsKeyValueStore` с префиксом `lifesim.settings.`. «По умолчанию» не стирает выбранный язык.
- Изменение режима окна или разрешения после Apply открывает подтверждение с обратным отсчётом 15 с по реальному времени (`Time.realtimeSinceStartupAsDouble`, не зависит от `timeScale`). «Оставить» подтверждает, «Отменить», таймаут и закрытие экрана возвращают прежние значения.
- Масштаб UI не меняет ассет `HudPanelSettings`: при ×1.25 и ×1.5 создаётся копия во время игры с уменьшенным reference resolution (1920×1080 → 1280×720 при ×1.5), при ×1 возвращается оригинал. Уменьшение анимации ставит класс `reduced-motion` (переходы 0 с) и выключает плавное движение камеры. Если уведомления о завершении выключены, `InteractionHudView.Notify` пропускает успешные карточки, ошибки остаются.
- Пауза: кнопка «Настройки» в карточке паузы, новый маршрут `UiRoute.Settings` поверх `Pause`, время остаётся на паузе. Esc и «Назад» возвращают на карточку паузы с фокусом на кнопке «Настройки». Повторный Esc закрывает паузу. Фокус клавиатуры держится внутри экрана, всплывающие списки дропдаунов не выбивают его.
- Язык один для меню, игры и настроек: экран берёт тексты из `TextService`. При смене языка он перепривязывается без перезагрузки сцены, сохраняя открытую вкладку и прокрутку. Очередь действий и пауза не трогаются.
- Добавлено 11 ключей (`settings.apply`, `settings.unsaved`, `settings.apply_failed`, `settings.display_mode`, `settings.unlimited`, `settings.audio`, `settings.interface`, `settings.reduced_motion`, `settings.success_notices`, `settings.revert_in`, `settings.keep`) во всех 13 локалях, импортированы в String Tables. Переводы написаны агентом, их нужно вычитать.

## Файлы

- Новые:
  - `Runtime/Infrastructure/Settings/SettingsKeyValueStore.cs`;
  - `Runtime/Presentation/UI/Settings/` (`GameSettings.cs`, `SettingsScreenView.cs`, `UiPreferences.cs`);
  - `UI/Screens/Settings/Settings.uxml` и `Settings.uss`.
- Изменены:
  - `UiShellView.cs`, `UiRouter.cs`, `InteractionHudView.cs`, `MainMenuBootstrap.cs`;
  - три scope в `Runtime/Bootstrap` (регистрация `GameSettings`);
  - `Hud.uxml`, `MainMenu.uxml`, `DesignSystem.uss`;
  - ссылки на `RD.Foundation` в asmdef Infrastructure, Presentation, Bootstrap и тестов, а также `RD.Menus` в PlayMode-тестах;
  - `UIStrings.csv` и String Tables.
- Тесты:
  - `Tests/EditMode/SettingsStorageTests.cs`;
  - `Tests/PlayMode/SettingsPlayTests.cs`;
  - образец `{seconds}` в `LocalizationTests`.

## Проверки

- Компиляция PASS, ошибок консоли нет. Импорт локализации PASS.
- EditMode PASS:
  - `SettingsStorageTests` 4/4: язык идёт через `LanguagePreference`, остальное через store, reset не стирает язык, масштаб UI;
  - `Localization` 76/76: 13 локалей и плейсхолдеры, включая новый `{seconds}`;
  - `ArchitectureTests` 6/6.
- PlayMode `SettingsPlayTests` PASS 6/6:
  - пауза → настройки → Esc → пауза → Esc → игра, фокус и время на паузе;
  - 13 языков в списке; японский применяется без перезагрузки, вкладка и очередь сохраняются, тексты паузы тоже меняются;
  - откат режима окна по истечении отсчёта при `timeScale = 0`;
  - «Оставить» подтверждает, FPS применяется;
  - ×1.5, уменьшение анимации и фильтр успешных уведомлений, затем «По умолчанию» с сохранением языка;
  - главное меню открывает тот же экран; китайский язык сохраняется и читается новой сценой после перезагрузки.
- Регрессия PlayMode PASS:
  - `UiShellPlayTests` 5/5;
  - `LeaveToMenuPlayTests` 5/5;
  - `SessionLifecyclePlayTests` 5/5;
  - `NotificationPlayTests` 6/6;
  - `LiveHudPlayTests` 12/12;
  - `ContextMenuPlayTests` 15/15;
  - `ActionQueueHudPlayTests` 4/4;
  - `HouseholdSwitcherPlayTests` 4/4;
  - `WillowbrookMapPlayTests` 3/3;
  - `InteractionPrototypePlayTests` 18/18;
  - `SharedHudPlayTests` 6/6.
- Кадры 720p при ×1.5: [английский](../Docs/Evidence/UI-07/settings-720-150.png) (до замены подписи масштаба на «×1.5») и [японский](../Docs/Evidence/UI-07/settings-ja-720-150.png). CJK и длинные строки помещаются.
- Полный прогон EditMode/PlayMode — NOT RUN. Standalone-сборка и реальная смена разрешения в плеере — NOT RUN: в Editor `Screen.SetResolution` не меняет окно, проверена только логика подтверждения и отката.

## Замечания

- После перезапуска Editor (он остановился на «Enter Safe Mode?» из‑за моей ошибки компиляции, она исправлена) окно Game потеряло фокус. Из‑за этого перетаскивание в `ActionQueueHudPlayTests` один раз не прошло. После фокуса на Game view тест прошёл 4/4.
- Откат дисплея применяет страницу целиком. Если игрок поменял другие строки и не применил их, они применятся вместе с откатом. Это редкий случай, оставлен как долг.
- Отдельного размера текста нет, его роль выполняет масштаб UI.
- PlayerPrefs Editor после кадров возвращены: язык `en`, ключи `lifesim.settings.*` удалены.

Сверены Tasks UI-07 (таблица §20 и критерии §23), README модуля `RD.Menus` и исходники `SettingsPage`, `SettingsPageView`, `SettingRows`, `LanguagePreference`, `TextServiceFactory`, `UiRouter`, `UiShellView`, `MainMenuBootstrap`. Модуль UnityTemplates `Modules/Core/Settings` не подключался: для этого нужно закрыть Unity, а `RD.Menus` уже покрывает модель настроек.

Следующая UI-задача — UI-08 «Camera и интерактивная карта».
