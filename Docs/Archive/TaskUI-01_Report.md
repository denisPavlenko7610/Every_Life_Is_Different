# UI-01 · Общие стили и слои интерфейса

13.12.2026 · PASS по приёмке UI-01. UI Toolkit. Общие токены, компоненты и семантические иконки находятся в `Assets/_Project/UI/Screens/Shared`. Их используют время и потребности в HUD, контекстное меню и кнопки главного меню. `MainMenu` по-прежнему открывает игру через существующие RD.Menus, SceneNavigator и TextService. Новых игровых строк нет.

- Общая палитра, типографика, шкала отступов, радиусы, кнопки и состояния focus/hover/pressed/disabled. Для текста контраст по sRGB: основной 11.23:1, primary 4.73:1, disabled 5.37:1. Контраст границы focus на светлой карточке 6.06:1. Disabled отмечен курсивом и цветом.
- HUD, главное меню и контекст используют текущий HudPanelSettings с reference 1920×1080. Пассивные слои созданы в Hud.uxml: overlay, HUD, panel, context, tooltip, toast, modal, loading. Маршрутизация, перехват ввода модальным окном и управление паузой относятся к UI-02.
- Nunito (SIL OFL) используется для девяти локалей, четыре варианта Noto Sans CJK (SIL OFL) назначаются непосредственно видимому корню каждого экрана. Карты символов покрывают непробельные символы всех 13 столбцов UIStrings.csv. Четыре OTF занимают около 22.1 MiB как исходные файлы. Kenney game icons (CC0) загружаются из имеющихся ассетов; класс `ui-icon` даёт иконку информации при отсутствии семантического класса.
- `LifeSim → UI → Design System` открывает редакторскую витрину с реальным фоном прототипа, фокусом, disabled, длинной строкой, Toggle, карточкой, прогрессом, ScrollView, поиском, сеткой, toast, dialog и примерами empty/error/loading. Она находится под Editor, вне игровых сцен. Поведение будущих окон подключается в их задачах.

Кадры Unity: [предпросмотр](../Docs/Evidence/UI-01/preview.png), [HUD 720p](../Docs/Evidence/UI-01/hud-720.png), [контекстное меню 1440p](../Docs/Evidence/UI-01/context-1440.png), главное меню [720p](../Docs/Evidence/UI-01/menu-720.png) и [1440p](../Docs/Evidence/UI-01/menu-1440.png). Кадры хранятся локально в игнорируемой Git папке Evidence.

## Проверка

- PASS: Unity завершила компиляцию без ошибок. Фактические размеры Game View 1280×720 и 2560×1440 проверены через Screen.width/height.
- PASS: два PlayMode-набора, LiveHudPlayTests 9/9 и SessionLifecyclePlayTests 5/5. Проверены рендеримые подписи главного меню, шрифты HUD и размеры подписей во всех 13 локалях, перенос длинной немецкой строки, цвет рамки фокуса и стили отключённой кнопки.
- PASS: в зависимостях двух включённых игровых сцен нет ассетов `Editor/UI`. Standalone build — NOT RUN.
- Полный прогон: EditMode 623/623 PASS, PlayMode 59/70 FAIL. Все 11 падений совпадают с исходным прогоном UI-00, включая отказ возврата на NavMesh. PlayMode по владению слотом A07/T22 прошёл.

Для ручной проверки открыть главное меню и пройти по кнопкам с клавиатуры. Затем в прототипе открыть контекст кровати рядом с краем экрана и посмотреть, что на кнопке появляется видимая рамка фокуса, длинный перевод умещается, а пустая область HUD пропускает клик. Standalone и полный проход с физической клавиатурой остаются NOT RUN.

Прочитано: Docs/README, DOCUMENT_INDEX, Tasks §§20 и 23 (UI-00–UI-02), отчёт UI-00, UI_DESIGN §§2, 15–18, UI_UX, PROJECT_STRUCTURE §0, TESTING (UI PlayMode), PROJECT_STATUS, UnityTemplates Menus и ScreenNavigation README. Справка Pipeline: scripts, scenes, capture, editor-lifecycle-and-observability, runtime, build-and-compilation.
