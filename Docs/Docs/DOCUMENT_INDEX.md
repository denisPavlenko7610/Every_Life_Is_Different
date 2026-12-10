# LifeSim — карта документации и статус

GDD — канонический источник обещания игроку, игрового опыта и продуктового объёма. Специализированные документы раскрывают конкретные системы и процедуры, но не расширяют scope. При противоречии остановиться и запросить решение владельца; общие правила работы задают корневой `AGENTS.md` и `Docs/AGENTS.md`.

Отчёт внепланового прототипа размещения мебели: [OutOfPlan_BuildPlacement_Report.md](OutOfPlan_BuildPlacement_Report.md).
Отчёт Task 026 (PARTIAL, move blocker): [Task026_Report.md](Task026_Report.md).
Отчёт консолидации очередей TASK/LD/UI: [OutOfPlan_TasksConsolidation_Report.md](OutOfPlan_TasksConsolidation_Report.md).

## Карта документов

| Документ | Когда читать |
|---|---|
| [GDD](GDD.md) | Источник истины по видению, игровому опыту, границам Core/demo/1.0 и приоритетам продукта |
| [FUNCTIONAL_SPEC](FUNCTIONAL_SPEC.md) | Дополнительный ориентир по возможным сценариям и реализации; не задаёт обязательный объём |
| [MVP_SCOPE](MVP_SCOPE.md) | Перед предложением изменения scope; содержит порядок согласования, а не повторный список функций |
| [ROADMAP and gates in Tasks](../Tasks.md#roadmap-gates) | Для крупных этапов, gates и коммерческой проверки |
| [../Tasks.md](../Tasks.md) | Единственный список задач TASK/LD/UI, их статусов, зависимостей и критериев; профильные спецификации остаются отдельными документами |
| [PROJECT_STATUS](PROJECT_STATUS.md) | Перед работой и после каждой задачи: фактическое состояние, проверки и блокеры |
| [DECISIONS](DECISIONS.md) и [OPEN_QUESTIONS](OPEN_QUESTIONS.md) | Перед решением или при обнаружении противоречий: принятые решения и открытые вопросы |
| [ARCHITECTURE](ARCHITECTURE.md) и [SIMULATION](SIMULATION.md) | Перед изменением границ реализации или правил симуляции |
| [GAMEPLAY_RULES](GAMEPLAY_RULES.md) и [GLOSSARY](GLOSSARY.md) | Для инвариантов игрового мира и согласованной терминологии |
| [INTERACTIONS](INTERACTIONS.md), [CHARACTER_SOCIAL](CHARACTER_SOCIAL.md), [WORLD_GENERATION](WORLD_GENERATION.md) | Для действий, социальных систем и генерации мира |
| [ECONOMY_CAREERS](ECONOMY_CAREERS.md), [HOUSING_BUILD](HOUSING_BUILD.md), [FAMILY_DESIGN](FAMILY_DESIGN.md), [BUSINESS_DESIGN](BUSINESS_DESIGN.md) | Для экономики, жилья, семьи и предприятий |
| [STORY_EVENTS](STORY_EVENTS.md), [DIALOGUE_LOCALIZATION](DIALOGUE_LOCALIZATION.md) | Для событий, знаний, диалогов и их локализации |
| [CONTENT](CONTENT.md), [CONTENT_PIPELINE](CONTENT_PIPELINE.md) | Для авторских примеров и правил подготовки/проверки контента |
| [GameData/README](GameData/README.md), [CATALOG_INDEX](GameData/CATALOG_INDEX.md), [BALANCE_GUIDE](BALANCE_GUIDE.md) | Перед задачей, прямо связанной с каталогами; данные предварительные и сами по себе не разрешают импорт или балансировку |
| [GameData/ECONOMY_BALANCE](GameData/ECONOMY_BALANCE.md), [CONTENT_RULES](GameData/CONTENT_RULES.md), [TEXT_RULES](GameData/TEXT_RULES.md), [CONTENT_VALIDATION](GameData/CONTENT_VALIDATION.md) | Для правил конкретных каталогов и их валидации |
| [UI_UX](UI_UX.md), [UI_DESIGN](UI_DESIGN.md), [AUDIO_VFX](AUDIO_VFX.md) | Перед задачами интерфейса, звука или визуальных эффектов: конвенции и целевой дизайн; задачи UI — в [../Tasks.md](../Tasks.md#ui-ux-tasks) |
| [ART_ASSETS](ART_ASSETS.md), [ART_BIBLE](ART_BIBLE.md), [SUPPORT_ASSETS](SUPPORT_ASSETS.md), [LEVEL_DESIGN](LEVEL_DESIGN.md), [CHARACTER_APPEARANCE](CHARACTER_APPEARANCE.md), [ANIMATION_CATALOG](ANIMATION_CATALOG.md) | Для художественного направления, ассетов и пространственного дизайна; задачи по карте — в [../Tasks.md](../Tasks.md#level-design-tasks) |
| [ASSET_REGISTER.csv](ASSET_REGISTER.csv), [AssetAudit_001](AssetAudit_001.md), [WORLD_ASSET_AUDIT](WORLD_ASSET_AUDIT.md), [ASSET_PIPELINE](ASSET_PIPELINE.md), [THIRD_PARTY_NOTICES](THIRD_PARTY_NOTICES.md) | Перед выбором, импортом или выпуском сторонних ресурсов |
| [DATA_MODEL](DATA_MODEL.md), [PROJECT_STRUCTURE](PROJECT_STRUCTURE.md), [CODE_CONVENTIONS](CODE_CONVENTIONS.md) | Перед изменением моделей данных, структуры проекта или кода; сверяться с реальным репозиторием |
| [ACTION_SYSTEM](ACTION_SYSTEM.md), [IMPLEMENTATION_STATUS](IMPLEMENTATION_STATUS.md), [TESTING](TESTING.md) | Перед изменением действий, очереди и эффектов; фактическая готовность систем; команды тестов и покрытие сценариев |
| [SCENES_PREFABS](SCENES_PREFABS.md), [SAVE_PERSISTENCE](SAVE_PERSISTENCE.md), [GIT_WORKFLOW](GIT_WORKFLOW.md) | Для сцен/префабов, сохранений и правил работы с Git |
| [GAME_EDITIONS](GAME_EDITIONS.md), [DEMO_DESIGN](DEMO_DESIGN.md), [DEMO_SAVE_TRANSFER](DEMO_SAVE_TRANSFER.md), [EDITION_TEST_MATRIX](EDITION_TEST_MATRIX.md) | Перед задачами Demo/Full и переноса сохранений |
| [BUILD_PIPELINE](BUILD_PIPELINE.md), [BUILD_RELEASE](BUILD_RELEASE.md), [STEAM_INTEGRATION](STEAM_INTEGRATION.md), [STEAM_PAGE](STEAM_PAGE.md), [RELEASE_CHECKLIST](RELEASE_CHECKLIST.md) | Перед подготовкой сборок, Steam-страницы или выпуска |
| [QA_PLAYTEST](QA_PLAYTEST.md), [PERFORMANCE_BUDGET](PERFORMANCE_BUDGET.md) | Для критериев тестирования, игровых проверок и замеров производительности |
| [LEVEL_DESIGN_TASKS](LEVEL_DESIGN_TASKS.md), [UI_DESIGN_TASKS](UI_DESIGN_TASKS.md) (архивы) | Исторические копии исходных очередей; актуальные задачи и критерии — только в [../Tasks.md](../Tasks.md) |
| [Task021_Report](Task021_Report.md), [OutOfPlan_LocalizationImport_Report](OutOfPlan_LocalizationImport_Report.md), [OutOfPlan_VisualAcceptance_Task005_Report](OutOfPlan_VisualAcceptance_Task005_Report.md), [OutOfPlan_SceneSwitcher_Report](OutOfPlan_SceneSwitcher_Report.md), [OutOfPlan_UnityTemplatesPin_Report](OutOfPlan_UnityTemplatesPin_Report.md), [OutOfPlan_UnityTemplatesAutoUpdate_Report](OutOfPlan_UnityTemplatesAutoUpdate_Report.md), [OutOfPlan_GitHistoryCleanup_Report](OutOfPlan_GitHistoryCleanup_Report.md), [OutOfPlan_AssetLicenses_Report](OutOfPlan_AssetLicenses_Report.md) | Отчёт незакрытой Gate-задачи 021 и отчёты по незакрытым внеплановым работам и блокерам; актуальное состояние см. в `PROJECT_STATUS.md` |

