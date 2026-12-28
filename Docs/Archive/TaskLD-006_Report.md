# Task LD-006 — Shared Modular World Kit

Дата: 15.12.2026  
Статус: **PARTIAL / NOT ACCEPTED**

## Итог

Подготовлен Editor builder для переиспользуемого уличного/домашнего набора, project-owned low-poly замен для недостающих мелких props, house-kit fragment и prefab-композиции для проверки стыков. Но последняя версия builder не скомпилирована и не запускалась: Unity Editor перестал отвечать после полного EditMode test timeout. Существующий `worldkit_manifest.csv` относится к предыдущей версии и всё ещё указывает Sushi-паки для `floor_wood`, `porch_light` и `bench_public`; эти outputs нельзя считать финальными и выпускать.

## Изменения

- Добавлен `SharedModularWorldKitBuilder`: menu-invoked генератор, source/license preflight, сохранение исходных URP shaders/textures в project palette variants, collision guards и generated labels.
- В актуальной конфигурации builder описывает 42 module IDs: фасады, стены/углы, окна/двери, полы/крыши, дорожные варианты, тротуары, растительность/цветы, ограды/ворота, мебель/светильники и клумбу. Набор использует Quaternius Downtown/Nature/House Interior либо проектные low-poly meshes.
- Legacy Sushi wrappers заменяются только при совпадении builder labels, source path, materials и ожидаемых transforms; оригинальные файлы стороннего пака не менялись. Перезапись/миграция **не выполнена**, пока Editor недоступен.
- В builder добавлены `HouseKit_Standard`, `ConnectionPreview`, CSV registry с measured bounds/pivots/scales/rotations/licenses, идемпотентность и проверки существующих outputs.
- Добавлены `SharedModularWorldKitTests`: source/license evidence, IDs, pivots/colliders, метрические размеры двери и деревянного пола, палитры/texture preservation, клумба, house hierarchy, стыки дороги/тротуара, 90° rotation, registry и GUID-preserving rerun.
- Обновлены `PROJECT_STATUS.md` и эта запись в `DOCUMENT_INDEX.md`. `Tasks.md` не изменялся: LD-006 остаётся открытой.

## Пути

- `Assets/_Project/Editor/World/SharedModularWorldKitBuilder.cs`
- `Assets/_Project/Tests/EditMode/SharedModularWorldKitTests.cs`
- `Assets/_Project/Prefabs/WorldKit/` и `Assets/_Project/Art/Materials/WorldKit/`, `Assets/_Project/Art/WorldKit/Meshes/` — generated outputs предыдущей ревизии, не финально проверены.
- `Docs/Docs/PROJECT_STATUS.md`, `Docs/Docs/DOCUMENT_INDEX.md`, `Docs/Docs/TaskLD-006_Report.md`

## Проверки

- Предыдущая ревизия: targeted `SharedModularWorldKitTests` — **PASS 10/10**; эта проверка не относится к последнему коду после изменения road layout и замены Sushi-derived outputs.
- Предыдущая ревизия: `unity recompile` — **PASS**; актуальный builder после последних изменений — **NOT RUN** (Editor недоступен).
- Полный EditMode run с timeout 600 секунд — **NOT RUN / no verdict**; команда завершилась timeout. `test status` вернул `no_tests`.
- `unity command editor status` (timeout 60 секунд) и `unity status --until-ready` (timeout 120 секунд) — **NOT RUN / no response**. Editor не закрывался и не завершался принудительно.
- Текущий `worldkit_manifest.csv` содержит legacy строки `floor_wood`, `porch_light`, `bench_public` с источником `Sushi Restaurant Kit`; новый builder должен заменить их project-owned meshes и обновить manifest. Проверено поиском по manifest.
- Scene preview, visual review, screenshots и владелец-оценка единства стиля — **NOT RUN**. Ничего не сохранялось в сцену.

## Ограничения и блокеры

- `ART_ASSETS.md` §1 требует единое семейство Quaternius (кроме одобренных после A/B исключений); Sushi находится в P1 (§3) и в `AssetAudit_001.md` не имеет локально подтверждённой лицензии. Поэтому старые Sushi wrappers и registry не принимаются; код замены не был запущен.
- LD-006 зависит от визуального решения Task 001 по стилю улицы; оно всё ещё ждёт владельца. Техническую готовность или художественную приёмку не заявляю.
- Финальный `git status --short` показывает staged additions для WorldKit assets и builder, `SharedModularWorldKitTests.cs` имеет `AM`, `PROJECT_STATUS.md` — staged modification, `DOCUMENT_INDEX.md` и этот отчёт — unstaged/untracked. Я не менял index и не выполнял stage/unstage; не коммитить, пока владелец не сверит staged-снимок со stale manifest и текущими правками.
- Следующий шаг: дождаться доступного Unity Editor; выполнить `unity recompile`, явно запустить `LifeSim/World/Build Shared Modular World Kit`, проверить отсутствие Sushi в обновлённом registry, выполнить targeted и полный EditMode tests, затем вручную проверить `ConnectionPreview` и запросить приёмку стиля владельцем. До этого LD-006 остаётся открытой.

## Прочитанные документы

- `Docs/README.md`, `Docs/Docs/DOCUMENT_INDEX.md`, `Docs/Tasks.md` (запись LD-006), `Docs/AGENTS.md`.
- `Docs/Docs/LEVEL_DESIGN_TASKS.md` (LD-006), `Docs/Docs/ART_ASSETS.md` §§1–3, 5, `Docs/Docs/AssetAudit_001.md` §§2–3, 6–8.
- `Docs/Docs/PROJECT_STATUS.md`, `Docs/Docs/TaskLD-005_Report.md`.

## Дополнение 15.12.2026

- После исходной записи Unity Editor стал доступен: `unity recompile` вернул `up_to_date` без ошибок; после UI-08 Editor оставлен `ready`, Play Mode stopped, сцена clean. Это снимает только прежний blocker доступности Editor.
- Запуск `SharedModularWorldKitBuilder`, обновление `worldkit_manifest.csv` и повторные WorldKit EditMode tests по-прежнему **NOT RUN**; старые Sushi-строки не изменялись. UI-08 тесты не относятся к LD-006 acceptance.
- Staged outputs и индекс Git не менялись. LD-006 остаётся **PARTIAL / NOT ACCEPTED**: требуется безопасно выполнить генерацию/проверки и получить owner approval стиля Task 001.

## Дополнение 17.12.2026

- Builder успешно распознал legacy owned-mesh wrappers и measured scale `floor_wood`; `floor_wood`, `porch_light` и `bench_public` переведены на project-owned meshes, `worldkit_manifest.csv` обновлён. GUID существующих prefab сохранены.
- Unity recompile: **PASS**, 0 ошибок, 15 предупреждений. `SharedModularWorldKitTests`: **PASS 11/11**, включая повторную сборку, registry и сохранение GUID; Console после проверки — 0 ошибок.
- Полный пакетный EditMode после миграции: **PASS 696/696** (NUnit XML сохранён во временной папке сессии). Полный PlayMode — **NOT RUN**: CLI отказал с сообщением, что проект уже открыт в Editor (PID 25692); прежний PlayMode 125/125 был до миграции. Визуальная проверка `ConnectionPreview` и приёмка стиля владельцем — **NOT RUN**.
- LD-006 остаётся **PARTIAL / NOT ACCEPTED** до визуальной приёмки Task 001 и полного подтверждения оставшихся критериев.