# Отчёт вне плана — автоматическое обновление UnityTemplates

Дата: 08.12.2026.

## Результат

- В `Tools/Link-UnityTemplates.ps1` добавлено автоматическое получение настроенного upstream и fast-forward текущей ветки при чистом checkout.
- Ветка не переключается; локальные изменения, расходящаяся история, отсутствие upstream или ошибка fetch не перезаписываются. В этих случаях linker выводит предупреждение и использует текущие локальные файлы.
- Commit pin не требуется. Запуск с `-WhatIf` пропускает сетевое обновление.

## Изменения

- Добавлена проверка Git checkout, текущей ветки, настроенного upstream и чистоты рабочего дерева перед fast-forward.
- Обновлены инструкции в `AGENTS.md`, статус в `PROJECT_STATUS.md` и индекс документации.
- В `OutOfPlan_UnityTemplatesPin_Report.md` добавлена пометка о последующем включении автоматического обновления.
- Репозиторий `UnityTemplates` и его локальные изменения не редактировались.

## Файлы

- `Tools/Link-UnityTemplates.ps1`
- `AGENTS.md`
- `Docs/Docs/PROJECT_STATUS.md`, `Docs/Docs/DOCUMENT_INDEX.md`, `Docs/Docs/OutOfPlan_UnityTemplatesPin_Report.md`
- Этот отчёт

## Проверки

- PASS — PowerShell parser: синтаксических ошибок нет.
- PASS — `Tools/Link-UnityTemplates.ps1 -WhatIf`: семь junction показаны как планируемые; fetch и fast-forward пропущены.
- PASS — `git diff --check` для изменённых файлов.
- NOT RUN — реальный fetch/fast-forward: соседний checkout UnityTemplates содержит незакоммиченные изменения; реальное обновление могло бы изменить refs, поэтому проверен только безопасный dry-run.
- NOT RUN — Unity compile и тесты: содержимое шаблонов и junction не менялись.

## Ручные шаги и ограничения

- При следующем обычном запуске linker попытается обновить ветку с настроенного upstream. Пока UnityTemplates остаётся изменённым, fast-forward будет пропущен, но fetch refs может выполниться.
- Чтобы обновиться, владелец должен сначала сохранить локальные изменения UnityTemplates и оставить checkout чистым; следующий запуск linker выполнит fast-forward, если обновление возможно без merge.
- При недоступной сети или diverged-ветке linker продолжит с локальной версией и покажет предупреждение.

## Следующий шаг

- После сохранения локальных изменений UnityTemplates запустить `Tools/Link-UnityTemplates.ps1` без `-WhatIf` и проверить обновлённый checkout и Unity Editor.