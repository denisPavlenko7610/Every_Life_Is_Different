# UI-08 — Камера и интерактивная карта города

Дата: 15.12.2026

Статус: **PASS (целевые acceptance checks)**

## Итог

Интерактивная 3D-карта Willowbrook использует текущие `CityDefinition`, реальные lot IDs и scene transforms. Карта работает через существующие `PrototypeCameraController`, `UiRouter`, `TownVisits` и action pipeline: фокус меняет только камеру, визит ставит настоящее действие к authoring entrance, закрытый участок не посещается. Поиск показывает только локализованные названия, адреса/IDs и жильцов, известных `TownVisits`; скрытых жителей он не раскрывает.

Маркеры сдвигаются внутрь экранной безопасной области и разводятся друг с другом, заголовком карты, карточкой участка и панелью времени. Поиск использует существующий `common.search`; новых видимых строк и ключей локализации не добавлено. Ключ уже заполнен для всех 13 поддерживаемых языков в `Docs/Docs/GameData/Texts/UIStrings.csv`.

## Изменения

- `Assets/_Project/Runtime/Presentation/UI/Map/TownMapView.cs`: поиск по локализованным местам, адресу/ID и известным жильцам; обновление результатов при смене языка; screen-safe clamping и детерминированное размещение маркеров без пересечения с активными UI-панелями.
- `Assets/_Project/UI/Screens/TownMap/TownMap.uxml` и `TownMap.uss`: локализуемое поле поиска и именованный заголовок карты для резервирования области маркеров.
- `Assets/_Project/Tests/PlayMode/WillowbrookMapPlayTests.cs`: регрессии поиска/privacy, 17 markers, стабильных IDs после `en → de`, длинных немецких подписей, широкой проекции, наложения на HUD/card, фокуса, реального визита/возврата домой и закрытого доступа.
- Скриншот: [Willowbrook map — UI-08](../Docs/Evidence/LD-005/map-ui-08-live.png), capture `2560×1440`, locale `en`, сцена `Willowbrook`.

## Проверки

- Unity Editor `7000.0.0b1`, Pipeline `1.1.0`; после проверки Editor `ready`, Play Mode stopped, исходная `InteractionPrototype` восстановлена, сцена clean, auto-tick выключен.
- `unity recompile`: **PASS**, `up_to_date`, ошибок компиляции 0; целевой PlayMode тестовый файл собрался и прошёл 5/5.
- Целевой PlayMode `WillowbrookMapPlayTests`: **PASS 5/5**, 0 failed; включая поиск по известному жильцу без утечки неизвестных, `Focus` без перемещения игрока и путь `Visit` к авторской точке входа.
- После capture, теста и восстановления `console status`: `compilationFailed=false`, текущих ошибок/предупреждений 0; `console get --since 829 --since-session ce8b3fef9ac44c03a1a749c9f31aa3d1 --level warn`: новых записей нет. В Console остаётся cumulative history предыдущих сессий; её записи не очищались и в этом задании не расследовались.
- Проверка длинных немецких labels использовала `Camera.aspect = 21:9`; все 17 markers оставались внутри текущего Game View и не перекрывали друг друга, заголовок, time panel или открытую карточку участка. Capture выполнен в `2560×1440` (16:9); нативный экранный layout/capture при Game View 21:9 — **NOT RUN**.

## Не проверено / ручной шаг

- Отдельный Cedar Hills fixture/карта пока не готов; переиспользование общего view на втором городе — **NOT RUN** (условие задачи «если готова»).
- PNG существует локально, но `Docs/Docs/Evidence` исключён `.gitignore`; не менял ignore rules и не добавлял файл в Git index.
- Для ручного повторения: открыть `Assets/_Project/Scenes/Willowbrook.unity`, войти в Play Mode, нажать `M`, найти `Willow Park`, выбрать участок, проверить `Focus`, возврат клавишей `M`, затем `Visit`. Для полного визуального stress check выбрать Game View `21:9` и проверить те же маркеры и HUD.
- Полный EditMode/PlayMode suite и standalone build не запускались: для UI-08 выполнен целевой набор PlayMode.
- Следующая открытая задача не взята: `LD-007` ждёт LD-006/owner approval; в UI-09 уже есть menu/pause subflow, а save slots/GameFlow blocked; UI-10 ждёт generator; UI-11 не имеет runtime food/recipe name keys (корневой `GameData` пуст, строки есть только в preliminary `Docs/Docs/GameData`, импорт которых не разрешён); UI-12 зависит от UI-11 и placement/transactions. TASK-030 и зависимая цепочка blocked; UI-21 имеет неоднозначный scope. Узкий следующий шаг — получить production localization source или явное разрешение на текущие food/recipe data, затем заново оценить UI-11.

## Документы и разделы

- `AGENTS.md`, `Docs/AGENTS.md`, `Docs/README.md`, `Docs/Docs/DOCUMENT_INDEX.md`, `Docs/Tasks.md` §20 (UI-08 row) и §23 (UI-08 criteria, прочитанные до удаления закрытой задачи), `Docs/Docs/TESTING.md` (PlayMode).
- `Docs/Docs/UI_UX.md` §§1–6; поиск по `Docs/Docs/UI_DESIGN.md` не нашёл отдельного раздела о карте.
- `Docs/Docs/PROJECT_STATUS.md`; для оценки следующего UI blocker также прочитаны `Docs/Docs/ACTION_SYSTEM.md` §6.2 и `Docs/Docs/CONTENT_PIPELINE.md` §7. Ключ `common.search` найден в проверенной таблице `UIStrings.csv` и в Unity Shared Data.