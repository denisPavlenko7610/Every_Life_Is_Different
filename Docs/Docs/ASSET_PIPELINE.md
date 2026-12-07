# Организация ассетов и контента
v0.4 · уточняет ART_ASSETS, CONTENT_PIPELINE, THIRD_PARTY_NOTICES.

## Путь от скачивания до использования
1. Скачивание конкретной бесплатной редакции вне Git. Сохранить источник, автора, версию/дату, лицензионный текст и архив в локальном архиве владельца. Не выдавать кандидата за реально используемый ресурс.
2. Импорт только нужных файлов в ThirdParty с сохранением исходной структуры и meta. Не импортировать платные примеры, лишние demo scenes, неподходящие pipelines и гигабайты звуков.
3. Аудит rig, scale, materials, texture settings, animation clips, license. Проблемы записать в AssetAudit, не исправлять глобально весь проект.
4. Создать wrapper prefabs, project materials, clips/overrides и definitions в Assets/LifeSim. Runtime не зависит от именования vendor folders. Не менять vendor originals без документированного основания.
5. Присвоить стабильный definition ID (например item.bed.single.01), source asset GUID и локализованные keys. GUID Unity используется для authoring reference, domain ID — для save и правил. ID не переиспользуется при удалении предмета.
6. Включить в нужный edition catalog, проверить references, interaction anchors, лицензии и фактическое содержимое build. Обновить реестр лицензий.

## Материалы и графика
Одна approved palette по ART_BIBLE, один character family. Дополнительные palette variants по проектным материалам. Не копировать один и тот же mesh/texture для цвета. Учитывать batching и texture atlas, но не внедрять оптимизации без замеров. Настроить import units и transforms на тестовой сцене. Для анимаций хранить таблицу rig, clip, loop/root motion, pose anchors, source license; не придумывать clip names. Локальные производные материалы и prefab variants в project-owned paths. UI SVG импортировать поддерживаемым в установленной Unity способом; при необходимости PNG с достаточным разрешением, не добавлять пакет молча.

## Каталоги
Content/Definitions — авторские ScriptableObjects или другой утверждённый формат; Content/Catalogs — явные ссылки на наборы. Source CSV в Docs на раннем этапе — гипотеза, не production data. Если введён importer, определить единый источник правды и детерминированный output: запрет ручного редактирования generated files, dry-run diff, duplicate ID/references validation, локализация placeholders, диапазоны чисел. Не поддерживать параллельно две редактируемые версии одних цен. Runtime использует immutable definitions, не редактирует assets. Данные Demo и Full переиспользуют общий ID catalog; правила выборки не подменяют предмет одноимённой копией.

## Edition packaging
Различать shared content, DemoAllowed selection и FullOnly. FullOnly означает исключение из demo dependency graph, а не папку, которая автоматически исключается Unity. Не держать глобальный Resources каталог, ссылающийся на все модели; проверить scene dependencies, Preloaded Assets, StreamingAssets, Resources, audio/localization catalogs, Addressables groups (если используются). Даже неактивный GameObject с asset reference может включить ресурс. Отдельный catalog per edition со ссылками на одни definitions. Если production scene с полной геометрией необходима для демо, считать её общей, не обещать исключение этих ассетов. Дополнительные помещения можно оставить закрытыми в общей сцене, но только если это осознанный budget choice. Не использовать удалённые каталоги или cloud CDN для offline игры.

## Обновление и удаление
Vendor pack upgrade — отдельная задача: резервная копия, diff, сохранить GUID или mapping, протестировать wrappers/materials/rig. Удаление definition с существующими saves требует migration/fallback; не пропускать silently. Изменения к лицензиям не теряют исходное evidence. Перед публичной сборкой запрет unverified лицензий в shipping files, проверить third-party notices и AI content register.

## Инструмент аудита (будущая задача)
Editor validator с read-only режимом по умолчанию: duplicate definition IDs, missing refs, invalid rig/anchor, forbidden full-only dependency, license state, localization keys. Отчёт severity/error/warning, asset path, ID, предлагаемый fix. Не чинить всё автоматически. Explicit Apply, undo/backup, idempotent generation. Проверка не должна импортировать все скачанные архивы или менять scene без согласия.
