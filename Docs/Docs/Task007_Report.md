# Task 007 — импорт определений v1

Дата: 08.12.2026. Начата по прямому указанию владельца до визуальной приёмки Task 005.

## Изменения

- Domain (`Runtime/Domain/Content`, без `UnityEngine`): неизменяемые `ItemDefinition`, `FoodDefinition`, `RecipeDefinition`, `ActionDefinition`, `ParameterDefinition`/`ParameterSet`, `GameEdition`, `GameDataCatalog` (резолвер по ID, `GetAvailableActionsForItem`, проверка дубликатов и ссылок).
- Infrastructure (`Runtime/Infrastructure/Content`): `GameDataDefinitionsAsset` (плоские строки каталог/ID/поля, отпечаток для обнаружения ручных правок) и `GameDataDefinitionLoader` (типизация, цены ×100 в минорных единицах, отказ при нецелых результатах).
- Editor (`Editor/Content/GameData/GameDataDefinitionImporter.cs`): меню `LifeSim/Content/Import Definitions (Dry Run)` и `Import Definitions...`; план с отчётом файл/строка/поле (`IMP001`–`IMP005`), идемпотентный upsert, без автоудаления, отказ при ручных правках ассета, проверка неизменности GUID.
- `effects`, `requirements`, `condition_hint` хранятся строками и не исполняются.
- Сгенерирован `Assets/_Project/Content/Definitions/GameDataDefinitions.asset` (1 220 строк: Items 526, Food 162, Actions 256, остальное — Recipes и Parameters; ~4,2 МБ).

## Проверки

- PASS — dry-run на реальных CSV: 1 220 добавлено, 0 ошибок, 0 предупреждений, 1 info (`GD033`).
- PASS — повторный импорт без изменений: 0 добавлено, 0 обновлено, 1 220 без изменений; GUID ассета `1c779c09…` сохранён.
- PASS — резолвер на реальных данных: `bed_basic`, цена 18 000 минорных единиц; фильтр demo/full на уровне действия: у 133 из 526 предметов набор действий различается между изданиями.
- PASS — EditMode 123/123 (включая 6 тестов `GameDataDefinitionTests`: загрузка и фильтр издания, висячие ссылки рецептов, нецелые цены, составные ключи параметров, строки ошибок CSV, идемпотентность и отсутствие удаления).
- PASS — Console: 0 ошибок компиляции.
- NOT RUN — PlayMode (код Task 007 не затрагивает сцены).

## Замечания

- `GameDataDefinitionsAsset.ReplaceImportedRows` публичен для Editor-сборки; runtime использует только `Rows` (только чтение) и строит неизменяемые определения. Закрыть через `InternalsVisibleTo` — при появлении runtime-потребителя.
- Ассет ~4,2 МБ текстового YAML; решение по LFS для сырых паков к нему не относится.
- Остальные каталоги импортируются в своих задачах.

## Следующий шаг

Task 008 — игровые часы, календарь, скорости, пауза (зависит от 007).
