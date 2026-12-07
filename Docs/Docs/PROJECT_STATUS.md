# Статус проекта

Обновлено 08.12.2026. Единственный источник правды по списку работ — `Docs/TASK_LIST.md` (выполненные задачи из него удаляются).

| Область | Статус | Подтверждение |
|---|---|---|
| Unity 7 `7000.0.0a23`, URP, VContainer, Input System, AI Navigation | PASS: `unity recompile` reports no compile errors | `unity recompile`; `Tools/Invoke-UnityPreflight.ps1` |
| Task 001 (визуальный прототип) | ЖДЁТ приёмки владельца (стиль улицы) | `AssetAudit_001.md`; отдельный отчёт задачи в репозитории отсутствует |
| Task 002 (клик-перемещение, 3 действия) | ЖДЁТ визуальной приёмки владельца | EditMode 53/53 PASS, PlayMode 10/10 PASS, повторная генерация PASS; мышиные клики и визуальная проверка — NOT RUN; отдельный отчёт задачи отсутствует |
| Генераторы прототипов | УДАЛЕНЫ по решению владельца; сцены, конфигурация и ассеты сохранены | C#-ссылок на удалённые типы нет; `unity recompile` PASS, EditMode 112 тестов без падений |
| Структурирование Interaction | ВЫПОЛНЕНО по утверждённому плану | `LifeSim.Interaction`, D28; EditMode 53/53 PASS, PlayMode 10/10 PASS |
| Task 003 (пакет решений) | ВЫПОЛНЕНА | `DECISIONS.md` D20–D27; отдельный отчёт задачи в репозитории отсутствует |
| Task 004 (гигиена репозитория) | ВЫПОЛНЕНА | коммиты `45d095f69`, `e4b06dd66`; консоль без `IOException`; push не выполнялся; отдельный отчёт задачи в репозитории отсутствует |
| Безопасная очистка истории Git (вне плана) | Реализована только в `.bat`; PASS: preview и блокировка `--apply` на грязной копии; NOT RUN: перепись истории и push | `OutOfPlan_GitHistoryCleanup_Report.md`; отдельные Python-файлы не добавлены |
| Task 005 (ID каталога, привязки предметов сцены) | Реализация заявлена выполненной; визуальная приёмка НЕ ПРОЙДЕНА: уличный фрагмент изолирован, стиль требует подтверждения; 7 привязок `VERIFIED` (`bed_basic`, `fridge_basic`, `stove_basic`, `sofa_basic`, `table_basic`, `chair_basic`, `plant_basic`) возвращены в `AssetBindings.csv` 08.12.2026, валидатор 0 ошибок (GUID найдены в проекте) | `OutOfPlan_VisualAcceptance_Task005_Report.md`; ранее EditMode 54/54 и PlayMode 10/10; текущая Console: 2 ошибки, 18 предупреждений |
| Task 007 (импорт определений v1) | ВЫПОЛНЕНА по указанию владельца до визуальной приёмки Task 005 | `Task007_Report.md`; dry-run 1 220 строк, 0 ошибок; повторный импорт 0/0/1 220 без изменений, GUID сохранён; EditMode 123/123 PASS; PlayMode NOT RUN |
| Task 008 (игровые часы, календарь, скорости, пауза) | ВЫПОЛНЕНА; в сцену не подключена, проверка «камера и UI на паузе» в сцене NOT RUN | `Task008_Report.md`; EditMode 141/141 PASS (18 новых), PlayMode 10/10 PASS, `unity recompile` без ошибок |
| Task 009 (потребности) | ВЫПОЛНЕНА; решения по тяжёлым действиям и комфорту ждут подтверждения владельца | `Task009_Report.md`; EditMode 153/153 PASS (12 новых); правила собраны из реального каталога; PlayMode NOT RUN |
| Task 010 (эффекты бытовых действий) | ВЫПОЛНЕНА; решение по `sit`/комфорту ждёт подтверждения | `Task010_Report.md`; EditMode 165/165 PASS (12 новых), PlayMode 12/12 PASS (2 новых), Console без ошибок |
| Task 011 (очередь действий и автономия) | ВЫПОЛНЕНА на уровне логики; в сцену/HUD не подключена (нужен UI с локализацией) | `Task011_Report.md`; EditMode 181/181 PASS (16 новых); PlayMode NOT RUN |
| Task 012 (деньги и ledger) | ВЫПОЛНЕНА; `RD.Wallet` не использован (обоснование в отчёте) | `Task012_Report.md`; EditMode 194/194 PASS (13 новых); стартовый баланс из каталога 50 000 minor units; PlayMode NOT RUN |
| Task 013 (еда, рецепты, покупка продуктов) | ВЫПОЛНЕНА на уровне логики; в сцену не подключена; стартовые запасы заданы константой, подтвердить | `Task013_Report.md`; EditMode 208/208 PASS (14 новых); PlayMode NOT RUN |
| Task 006 (валидатор GameData) | Исправления подтверждены; ошибок и предупреждений данных нет | `GameDataValidatorTests` 53/53 PASS; валидатор 0 ошибок, 0 предупреждений, 1 info; `Items.actions` не проверяется на edition-утечку (фильтр на уровне `GetAvailableActionsForItem`) |
| Локальный Unity preflight | PASS: EditMode 112/112, GameData validation PASS | `Tools/Invoke-UnityPreflight.ps1`; `Logs/Preflight/20261207-214253-297/` |
| EditorTools Scene Switcher (вне плана) | PASS: подключён junction, настройки переведены на UI Toolkit; NOT RUN: компиляция, тесты и ручная проверка UI | LifeSim Pipeline pending; UnityTemplates Editor открыт; `OutOfPlan_SceneSwitcher_Report.md` |
| Подключение UnityTemplates | Реализовано; PASS: разбор PowerShell и dry-run; NOT RUN: реальный fetch/fast-forward, так как checkout UnityTemplates содержит локальные изменения | `Tools/Link-UnityTemplates.ps1`; `OutOfPlan_UnityTemplatesAutoUpdate_Report.md` |
| Управление геймпадом | РЕШЕНО; реализация запланирована в Task 074 | `DECISIONS.md` D29; `Docs/TASK_LIST.md` |
| `FUNCTIONAL_SPEC.md` | PASS: по запросу владельца сокращены §13, §14.1 и приложения B/C; документ уменьшен на 66 строк и остаётся необязательным ориентиром | Unity/tests NOT RUN |
| GameData v0.5 | CSV в Unity не импортирован; read-only валидация проходит без ошибок и предупреждений | `Library/LifeSim/GameDataValidation.txt`; осталось 1 info `GD033` |
| Переводы `GameData/UIStrings.csv` на 13 локалей | PASS: владелец принял существующие UI-строки как окончательные и проверенные; метки `draft_*` не требуют повторной проверки этого корпуса | Решение владельца от 07.12.2026; машинная проверка: 13 локалей, 0 пустых языковых ячеек во всех GameData CSV |
| Импорт GameData в Unity String Table (вне плана) | NOT RUN: импортёр и проверки готовы, но генерация заблокирована шестью неодобренными именами Actions/Items и 11 отсутствующими runtime-ключами | `OutOfPlan_LocalizationImport_Report.md`; EditMode 123/123 PASS; PlayMode 10/10 PASS; таблица и legacy `UiStrings.asset` не изменялись |
| Документация и инструкции агентов | PASS: входной маршрут и карта консолидированы; дублирующий scope удалён из обзорных документов, GDD не изменялся | `DOCUMENT_INDEX.md`; устаревшие закрытые отчёты удалены 08.12.2026 по запросу владельца; Unity NOT RUN |
| Очистка `Assets/ThirdPartyAssets` от демо-сцен, readme и превью (07.12.2026) | ВЫПОЛНЕНО: удалено 272 ассета (~112,6 МБ, 603 файла с `.meta`), лицензии сохранены; ссылок на удалённое 0, новых ошибок компиляции и импорта 0, EditMode 112/112 PASS | `AssetAudit_001.md`, раздел 8, четвёртый проход; контрольный скан GUID по 506 текстовым ассетам; `unity command console status` (`compilationFailed: false`), `unity command test run --mode editor` |
| Остальное (часы, потребности, деньги, ИИ, сейвы, генератор, сборки, Steam) | не реализовано | — |

## Блокеры

- Визуальная приёмка Task 002; Task 005 не принята до объединения квартиры с уличным фрагментом и решения по Sushi Kit без локально подтверждённой лицензии. Подробности: `OutOfPlan_VisualAcceptance_Task005_Report.md`.
- Лицензия Sushi Restaurant Kit, Phosphor Icons, Human Basic Motions, Dynamic Weather System не подтверждена локально.
- Unity String Table не генерируется до одобрения шести используемых имён из `Actions.csv`/`Items.csv` (`localization_status=owner_reviewed_final`) и добавления либо явного сопоставления 11 runtime-ключей со всеми 13 локалями; подробности в `OutOfPlan_LocalizationImport_Report.md`.
- Перепись Git-истории не запускалась: скрипт ожидаемо отказывает при текущих staged/unstaged/untracked изменениях. Перед `--apply` нужны чистый полный клон и получение всех нужных веток/тегов; серверные ветки, не полученные локально, сканер не видит.

## Следующий шаг

Задачи 007–013 выполнены. Следующая по плану — 014; визуальная приёмка Task 002 и Task 005 остаётся за владельцем. Открыто: политика LFS для сырых паков.

Для локализации: владелец подтверждает используемые имена действий/предметов и предоставляет недостающие runtime-строки; затем повторно запустить dry-run до подключения runtime service.
