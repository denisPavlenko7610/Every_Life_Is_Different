# Отчёт вне плана — Scene Switcher из UnityTemplates

Дата: 07.12.2026.

## Результат

- PASS — редакторский Scene Switcher подключён junction в `Assets/TemplateSources/EditorTools/Editor`; Runtime-код и пакеты не добавлялись.
- NOT RUN — компиляция и ручная проверка интерфейса: Unity Editor не загрузил Pipeline-сервер.

## Изменения

- В `UnityTemplates/Tools/Link-UnityTemplates.ps1` добавлена поддержка editor-only единицы `EditorTools`; linker выбирает существующие `Runtime`/`Editor` каталоги, поэтому инструмент без `Runtime` подключается штатно.
- В проектный `Tools/Link-UnityTemplates.ps1` добавлена единица `EditorTools`; junction-каталог исключён в `.gitignore`.
- Панель Preferences в `SceneSwitcherSettings.cs` переведена с IMGUI на UI Toolkit; README уточнён.
- Добавлены метаданные корня `EditorTools` с исходным GUID; метаданные `Editor` созданы штатным linker.
- На дату этого отчёта (`07.12.2026`) `UnityTemplates.revision` оставался без изменений: он содержал исходный каталог EditorTools, но ещё не содержал локальные правки UI Toolkit и linker. Junction использовал живую рабочую копию.
- `Docs/TASK_LIST.md` не изменялся: задача выполнена вне плана по прямому запросу владельца. Новых архитектурных решений и пакетов нет.

## Файлы

- `../UnityTemplates/Tools/Link-UnityTemplates.ps1`
- `../UnityTemplates/Assets/UnityTemplates/EditorTools/Editor/SceneSwitcherSettings.cs`, `../UnityTemplates/Assets/UnityTemplates/EditorTools/README.md`
- `Tools/Link-UnityTemplates.ps1`, `.gitignore`
- `Assets/TemplateSources/EditorTools.meta`, `Assets/TemplateSources/EditorTools/Editor.meta` и junction `Assets/TemplateSources/EditorTools/Editor`
- `Docs/Docs/PROJECT_STATUS.md`, `Docs/Docs/DOCUMENT_INDEX.md`, этот отчёт

## Проверки

- PASS — `Tools/Link-UnityTemplates.ps1 -WhatIf`: план распознал editor-only каталог и существующие junction без перезаписи.
- PASS — `Tools/Link-UnityTemplates.ps1`: завершился с кодом 0; `Editor` является junction на `../UnityTemplates/Assets/UnityTemplates/EditorTools/Editor`.
- PASS — GUID корневого `EditorTools.meta` совпадает с исходным; `Editor.meta` создан из метаданных UnityTemplates; junction исключён из Git.
- FAIL — `git diff --cached --check` отмечает конечные пробелы в пустых полях двух Unity `.meta`; метаданные оставлены точными копиями источников. Working-tree `git diff --check` проходит.
- NOT RUN — компиляция: `unity recompile --project-path ... --format json` завершился `EDITOR_CONNECTION_REFUSED`; затем `unity status --until-ready --timeout 120` вернул `STATUS_PIPELINE_LOAD_PENDING`.
- NOT RUN — EditMode-тесты UnityTemplates: `unity test` отказался запускать batch Editor, так как проект уже открыт (PID 14392); пользовательский Editor не закрывался. `unity status` для UnityTemplates не видит Pipeline-сессию.
- NOT RUN — меню переключения сцен: нет доступного Pipeline/Editor взаимодействия. До перекомпиляции Console уже содержала ошибки в несвязанном `Assets/_Project/Editor/Content/Localization/GameDataLocalizationImporter.cs`; их причина к Scene Switcher не установлена и файлы не менялись.

## Блокеры и ручные шаги

- Для LifeSim сфокусировать открытый Editor и дождаться загрузки Pipeline; затем проверить `unity status --until-ready --project-path C:\_DiskE\Projects\Unity\EveryLifeIsDifferent` и выполнить `unity recompile`.
- Для UnityTemplates не закрывать Editor без проверки несохранённой работы; после безопасного закрытия повторить `unity test ... --mode EditMode --filter RD.EditorTools.Tests` либо запустить тот же набор через Test Runner.
- После проверки сборки открыть список сцен в Scene Switcher. Компиляция, тесты и ручной UI остаются NOT RUN; требование commit template-изменений и обновления pin действовало на дату этого отчёта и снято последующим изменением от 08.12.2026.

## Последующее изменение — 08.12.2026

- Commit pin удалён по решению владельца. Linker использует текущие файлы локального checkout `../UnityTemplates`; он не выполняет `fetch`/`pull` и не требует commit. Уточнения и проверка описаны в `OutOfPlan_UnityTemplatesPin_Report.md`.

## Следующий шаг

- После восстановления Pipeline проверить компиляцию Editor-сборки и вручную открыть одну сохранённую сцену через Scene Switcher; другие функции UnityTemplates не подключать в рамках этой проверки.