# Отчёт: консолидация очередей задач

Дата: 10.12.2026 · Область: только `EveryLifeIsDifferent` (по уточнению владельца).

## Результат

- Единый актуальный источник порядка, статусов, зависимостей и критериев TASK, LD и UI — `Docs/Tasks.md`; профильные дизайн- и технические спецификации остаются отдельными документами и связаны ссылками из очереди.
- Исходные `LEVEL_DESIGN_TASKS.md` и `UI_DESIGN_TASKS.md` помечены архивами и ведут к активным разделам `Tasks.md`. Исторический текст сохранён; новые задачи из архивов не назначаются.
- Синхронизированы инструкции агентов, README, индекс документации, дорожная карта, статус проекта и `CODE_MAP.md`. Статусы и acceptance самих задач не менялись.

## Файлы

- `Docs/Tasks.md`
- `Docs/AGENTS.md`, `AGENTS.md`, `Docs/README.md`, `CODE_MAP.md`
- `Docs/Docs/DOCUMENT_INDEX.md`, `Docs/Docs/PROJECT_STATUS.md`, `Docs/Docs/ROADMAP.md`
- `Docs/Docs/LEVEL_DESIGN_TASKS.md`, `Docs/Docs/UI_DESIGN_TASKS.md`
- `Docs/Docs/OutOfPlan_TasksConsolidation_Report.md`

## Материалы, прочитанные для консолидации

- `Docs/README.md`, `Docs/Docs/DOCUMENT_INDEX.md`, `Docs/AGENTS.md`, корневой `AGENTS.md`.
- `Docs/Tasks.md`, разделы 19–23; исходные `LEVEL_DESIGN_TASKS.md` и `UI_DESIGN_TASKS.md`.
- `Docs/Docs/PROJECT_STATUS.md`, `Docs/Docs/ROADMAP.md`, соответствующие участки `CODE_MAP.md`.
- `Docs/Docs/MVP_SCOPE.md`, разделы «Источники истины» и «Изменение scope»; `Docs/Docs/FUNCTIONAL_SPEC.md`, §14.1.

## Проверки и ограничения

- Ссылки на документы и якоря единого списка: **PASS** — целевые файлы и якоря `task-000`, `roadmap-gates`, `level-design-tasks`, `ui-ux-tasks` существуют.
- `git diff --check`: **PASS** для незастейдженных изменений. `git diff --cached --check`: **FAIL** из-за ранее существовавших пробелов в конце строк в staged Unity prefab/`.meta` файлах и неизменённых строках `LEVEL_DESIGN_TASKS.md`; эти пользовательские изменения не трогались.
- Unity, компиляция и тесты: **NOT RUN** — изменение только документации.
- Соседние проекты не менялись.

## Следующий шаг

Не начинать следующую игровую задачу автоматически. `TASK-026` остаётся частичной и заблокированной до решения владельца о контракте перемещения мебели и активных/ожидающих резервах; см. `PROJECT_STATUS.md`.