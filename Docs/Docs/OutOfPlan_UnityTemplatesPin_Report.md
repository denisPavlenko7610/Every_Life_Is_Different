# Отчёт вне плана — удаление commit pin UnityTemplates

Дата: 08.12.2026.

## Результат

- PASS — проектный linker больше не требует SHA commit для `UnityTemplates` и использует содержимое текущего локального checkout.
- PASS — автоматические `fetch`/`pull` и переключение ветки не выполняются; решение об обновлении соседнего checkout остаётся за владельцем.
- Сохранена проверка совместимости версии Unity и штатное создание junction через linker `UnityTemplates`.

## Изменения

- Из `Tools/Link-UnityTemplates.ps1` удалены чтение `Tools/UnityTemplates.revision` и проверка `git merge-base --is-ancestor`.
- Файл `Tools/UnityTemplates.revision` удалён.
- В `AGENTS.md` и `PROJECT_STATUS.md` зафиксировано, что linker берёт локальный checkout как есть, а его обновление выполняется отдельно.
- В `OutOfPlan_SceneSwitcher_Report.md` отмечено, что прежнее требование commit pin для чистого checkout больше не действует.
- Репозиторий `UnityTemplates` не изменялся в рамках этой задачи; обновление его рабочей копии не автоматизируется.

## Файлы

- `Tools/Link-UnityTemplates.ps1`, `Tools/UnityTemplates.revision` (удалён)
- `AGENTS.md`
- `Docs/Docs/PROJECT_STATUS.md`, `Docs/Docs/DOCUMENT_INDEX.md`
- `Docs/Docs/OutOfPlan_SceneSwitcher_Report.md`, этот отчёт

## Проверки

- PASS — `Tools/Link-UnityTemplates.ps1 -WhatIf`: linker использует локальную папку `UnityTemplates` и планирует junction без изменения файлов.
- PASS — в активной конфигурации linker и инструкциях проекта больше нет чтения SHA pin или git ancestry-check.
- NOT RUN — Unity compile, тесты и проверка Editor UI: поведение Unity не менялось, а исходные блокеры Scene Switcher описаны в его отчёте.

## Ручные шаги и ограничения

- На новом компьютере разместить рядом локальный checkout `UnityTemplates`, запустить `Tools/Link-UnityTemplates.ps1` и обновлять сам checkout отдельно только по необходимости.
- Поскольку commit pin удалён, проект не гарантирует идентичность содержимого шаблонов между разными checkout; воспроизводимость зависит от локальной копии.

## Следующий шаг

- Продолжить проверку компиляции и ручного переключения сцен из `OutOfPlan_SceneSwitcher_Report.md`, когда Unity Pipeline станет доступен.

## Последующее изменение — 08.12.2026

- Утверждение выше, что автоматические `fetch`/`pull` не выполняются, описывает состояние после удаления pin и до отдельной задачи автообновления. Текущая безопасная логика обновления описана в `OutOfPlan_UnityTemplatesAutoUpdate_Report.md`.