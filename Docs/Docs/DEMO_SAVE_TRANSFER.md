# Перенос сохранений Demo → Full
v0.4 · отдельный контракт поверх SAVE_PERSISTENCE. Цель, не обещание уже работающей совместимости.

## Изоляция
Demo и Full имеют разные save namespaces под предсказуемым user data root. Не полагаться на равенство Application.persistentDataPath при разных ProductName. Зафиксировать company/product до первого public build; проверять реальные Windows paths. Предлагаемая логическая схема (физический root выбирается после platform test):
```
LifeSimData/
  Demo/Saves/<slotId>/world.json
  Full/Saves/<slotId>/world.json
  Transfers/<exportId>.lifesim
```
Не писать в чужую директорию без явного import, не искать личные файлы по всему диску. Если разные product roots, Full получает выбранный пользователем файл или явно известный demo path. Steam user scopes при интеграции SDK; локальные профили без Steam не должны автоматически присваиваться другому аккаунту. Export — опциональное удобство, путь выбирает пользователь. Settings и keybindings — отдельные данные, не часть мира.

## Header
saveId, worldId, schemaVersion, generatorVersion, contentVersion, buildVersion, sourceEdition, CityId, layoutVersion, worldGenerationProfileId, startGameMinute, currentGameMinute, RNG states, importedFromSaveId (при import). Edition в save — происхождение, не лицензия и не разрешение функции. Demo loader отклоняет Full snapshots. Full runtime policy управляет доступностью, не поле save.

## Import flow
1. Показать найденные совместимые demo slots / выбор файла. Прочитать bounded size, validate JSON/schema/IDs/paths; не выполнять код из файла и не распаковывать произвольный архив.
2. Скопировать snapshot в память или временную область; последовательные migrations schema/content/map. Не модифицировать оригинал.
3. Проверить definition IDs, CityId Willowbrook, совместимость layoutVersion и профиля, все ссылки и инварианты. Сохранить реальные отношения, деньги, jobs, property, event log, known facts, timers, RNG. Не вызывать WorldGenerator для существующих персонажей. При необходимости добавление новых сущностей — отдельная версия миграции, только новые IDs, доступные помещения и объяснимые события.
4. Создать отдельный Full slot с новым saveId, прежним worldId и provenance. Убрать только demo session cap; не перематывать время и не повторять эффекты cutoff. Pending actions по общей политике resume/cancel; не повторять pay/commit. Повторный import предлагает существующий импорт или отдельную копию, не перезаписывает.
5. Atomic write + backup + validate reload. Только после success открыть жизнь. При fail оставить исходный demo и остальные Full slots. Понятная ошибка, export сохранён.

## Cloud (позже)
Valve поддерживает Shared cloud APP ID между связанными apps: https://partner.steamgames.com/doc/features/cloud . Это возможность, а не автоматическая миграция. Steam Demos docs указывает, что оптимизация перехода с shared depots/cloud требует выпущенной полной игры: https://partner.steamgames.com/doc/store/application/demos . До этого не зависеть от shared storage. При внедрении определить root mapping, account namespace, file patterns, quota, sync/conflict UI. Не синхронизировать .tmp, debug logs, backups без решения. Cloud не меняет локальную схему snapshot. Не смешивать demo/full каталоги при sync и не удалять исходник после первого импорта. Тест двух компьютеров, offline edits, конфликтов, разного App ID и uninstall demo. Если cloud не готов, использовать локальный import.

## Fixtures и тесты
| Case | Expected |
|---|---|
| Demo day 3 → Full | Same worldId, CityId, layoutVersion, lot and unit IDs, state, time and RNG; Full can continue |
| Demo final minute → Full | Продолжение, нет повторной зарплаты/награды |
| Повторный import | Не разрушает текущий Full slot |
| Старая schema | Успешная миграция fixture или понятный отказ |
| Нет definition/map | Отказ без потери исходника, либо утверждённый migration |
| Full → Demo | Отклонено |
| Corrupt/truncated/oversized | Отклонено, ни один существующий save не изменён |
| IO fail | Сохранён source; retry возможен |
| Cloud conflict | Выбор/сохранение обеих копий, без молчаливой потери |
| Offline without Steam | Local import доступен в заявленных условиях |
Тест сравнивает canonical state с разрешёнными изменениями metadata/policy; не только визуальную картинку. Все fixtures синтетические, никаких реальных user saves в Git. Успех Steam переносов объявлять только после реального теста двух приложений.
