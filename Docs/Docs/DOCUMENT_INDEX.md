# LifeSim — карта документации и статус

Версия дополнения 0.2 · 07.12.2026 · проект A Life of Your Own (рабочее название).

Дополнение к исходному комплекту 0.1, а не новый GDD. Все новые числовые значения — стартовые гипотезы для тестов; они не расширяют обязательный объём демо. Не менять ранее принятые решения без подтверждения владельца. GDD определяет обещание игроку и scope, SIMULATION — общие правила симуляции, ARCHITECTURE — границы реализации, узкие документы уточняют соответствующую систему. При противоречии остановиться и записать вопрос в DECISIONS; не выбирать более сложное решение автоматически. AGENTS и текущая задача определяют разрешённые изменения кода.

## Документы дополнения

| Документ | Когда читать | Зачем |
|---|---|---|
| UI_UX.md | 001–003, затем перед каждой панелью | Стиль, экранные состояния, навигация, новости и доступность |
| AUDIO_VFX.md | 001 и полировка каждого действия | Музыка, фоли, ambient, VFX, импорт и приёмка |
| SUPPORT_ASSETS.md | Перед скачиванием | Бесплатные источники 2D/UI/аудио и правила лицензирования |
| INTERACTIONS.md | 002–004 | Единый исполнитель действий игрока и NPC, слоты, отмена |
| CHARACTER_SOCIAL.md | 003–006 | Потребности, характеры, социальные действия, память, обещания |
| WORLD_GENERATION.md | 005 | Seed, согласованность населения, разнообразие, fallback |
| ECONOMY_CAREERS.md | 005, затем расширение | Конкуренция за работу, деньги, жильё, экономические тренды |
| STORY_EVENTS.md | 006–007 | События, причинность, новости, режиссёр, реальные цепочки |
| DIALOGUE_LOCALIZATION.md | 007 | Контекстные реплики, правила знаний, формат и локализация |
| HOUSING_BUILD.md | После базовой симуляции | Квартиры, предметы, размещение, навигация |
| SAVE_PERSISTENCE.md | С первого сохраняемого состояния | DTO, транзакции, восстановление, миграции |
| QA_PLAYTEST.md | Каждый этап | Технические и игровые критерии, матрица тестов |
| CONTENT_PIPELINE.md | Перед массовым наполнением | Определения, редакторские инструменты, проверка AI-контента |
| RELEASE_CHECKLIST.md | Перед публичным демо | Steam, лицензии, доступность, диагностика и go/no-go |

## Документы, которые понадобятся позже (пока не создавать автоматически)

| Документ | Когда фиксировать | Причина |
|---|---|---|
| LEVEL_DESIGN.md | После визуального прототипа | Реальные размеры, планировка, доступы, точки маршрутов, состав зданий |
| ANIMATION_CATALOG.md | После импорта FBX | Точные клипы, rig, root motion, позы и ограничения; не выдумывать имена |
| Archive/ITEM_CATALOG.csv | Архив (D25), заменён GameData/Items.csv и Food.csv | — |
| CHARACTER_APPEARANCE.md | После выбора моделей | Допустимые комбинации одежды, волос и материалов, clipping |
| Archive/BALANCE_TABLES.csv | Архив (D26), заменён GameData/Parameters.csv | — |
| PERFORMANCE_BUDGET.md | После замеров прототипа | Целевой ПК, CPU/GPU/frame budget, память, время save/load |
| BUSINESS_DESIGN.md | После подтверждения рынка труда | Кафе/магазин: штат, спрос, расходы, обслуживание |
| FAMILY_DESIGN.md | После автономных отношений | Домохозяйства, раздельный/общий бюджет, предложения, расставания |
| STEAM_PAGE.md | После честных скриншотов | Название, описание, capsule, трейлер, локализация |
| BUILD_RELEASE.md | После первого реального билда | Воспроизводимая сборка, версии, деплой, rollback |
| THIRD_PARTY_NOTICES.md | По мере импорта | Только реально используемые файлы, авторы и лицензии |
| CHANGELOG.md | С первой играбельной версии | Фактические изменения, не планы |

Каждая будущая спецификация должна решать конкретную проблему производства. Не создавать пустые шаблоны ради количества документов. Не дописывать задачи 002+ до ревью фактических результатов 001.

## Дополнение v0.3 — предварительные спецификации

По запросу владельца созданы черновики ранее отложенных документов. Они не заменяют аудит и замеры. Старый раздел «пока не создавать» относится к окончательным версиям; текущие черновики допускается читать как проектные гипотезы. GDD и текущий task по-прежнему имеют приоритет.

| Файл | Когда читать |
|---|---|
| [MVP_SCOPE.md](MVP_SCOPE.md) | Перед каждым этапом |
| [GAMEPLAY_RULES.md](GAMEPLAY_RULES.md) | Перед реализацией домена |
| [LEVEL_DESIGN.md](LEVEL_DESIGN.md) | 001 и после greybox |
| [ART_BIBLE.md](ART_BIBLE.md) | 001 |
| [ANIMATION_CATALOG.md](ANIMATION_CATALOG.md) | После импорта |
| [CHARACTER_APPEARANCE.md](CHARACTER_APPEARANCE.md) | После выбора rig |
| [DATA_MODEL.md](DATA_MODEL.md) | Перед соответствующим task |
| [GLOSSARY.md](GLOSSARY.md) | При именовании |
| [BUSINESS_DESIGN.md](BUSINESS_DESIGN.md) | После демо |
| [FAMILY_DESIGN.md](FAMILY_DESIGN.md) | После отношений |
| [PERFORMANCE_BUDGET.md](PERFORMANCE_BUDGET.md) | После замеров |
| [STEAM_PAGE.md](STEAM_PAGE.md) | После реальных кадров |
| [BUILD_RELEASE.md](BUILD_RELEASE.md) | Перед первым билдом |
| [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) | При импорте |
| [PROJECT_STATUS.md](PROJECT_STATUS.md) | После каждого task |
| [OPEN_QUESTIONS.md](OPEN_QUESTIONS.md) | Перед затронутым решением |
| [BALANCE_GUIDE.md](BALANCE_GUIDE.md) | Перед балансировкой |
| GameData/Items.csv, Food.csv, Parameters.csv | После аудита и игровых замеров |
| ../CHANGELOG.md | Фактические изменения |

## Дополнение v0.4 — структура и редакции

Эти документы уточняют организацию исходников, жизненный цикл и выпуск. Новые политики — предлагаемые baseline, не подтверждённая реализация. При несовместимости с фактическим репозиторием или GDD сообщить владельцу.

| Документ | Когда читать | Назначение |
|---|---|---|
| [PROJECT_STRUCTURE.md](PROJECT_STRUCTURE.md) | До создания новых модулей | Дерево, asmdef, layer boundaries |
| [CODE_CONVENTIONS.md](CODE_CONVENTIONS.md) | Каждый code task | C#, команды, ownership, ревью |
| [SCENES_PREFABS.md](SCENES_PREFABS.md) | После 001 | Сцены, префабы, lifecycle |
| [ASSET_PIPELINE.md](ASSET_PIPELINE.md) | При импорте и сборке | Лицензии, IDs, edition dependencies |
| [GAME_EDITIONS.md](GAME_EDITIONS.md) | До реализации demo/full | Один проект, edition policy, scope |
| [DEMO_DESIGN.md](DEMO_DESIGN.md) | До proof of fun и демо | Содержание недели, cutoff, summary |
| [DEMO_SAVE_TRANSFER.md](DEMO_SAVE_TRANSFER.md) | До public demo | Миграции и перенос жизни |
| [BUILD_PIPELINE.md](BUILD_PIPELINE.md) | До сборок | Профили, manifests, проверка |
| [STEAM_INTEGRATION.md](STEAM_INTEGRATION.md) | До Steamworks setup | App IDs, depots, выпуск |
| [GIT_WORKFLOW.md](GIT_WORKFLOW.md) | С начала проекта | Git, LFS, safe agent work |
| [EDITION_TEST_MATRIX.md](EDITION_TEST_MATRIX.md) | До shipping builds | Регрессии обеих редакций |

## v0.5 — GameData
[GameData/README.md](GameData/README.md) — вход в каталоги; [GameData/CATALOG_INDEX.md](GameData/CATALOG_INDEX.md) — состав; ECONOMY_BALANCE, CONTENT_RULES, TEXT_RULES и CONTENT_VALIDATION описывают правила работы. Все данные предварительные.
