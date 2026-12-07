# Сборки и выпуск

v0.3 · план, не утверждённая CI или Steam-конфигурация. Использовать установленный Unity/URP, не менять версию без решения владельца.

## Воспроизводимый build
Зафиксировать commit, ProjectVersion.txt, manifest/lock, content version, generator version, save schema, target platform, build configuration и список сцен. Не включать prototype/debug scenes в релиз без основания. Dev build с диагностикой и release build с production settings. Windows x64 — исходная цель. Unity executable path и build method выбирать после инспекции проекта; не придумывать существующий script.

## Pipeline
1. Чистая рабочая копия или изолированная сборка, без удаления пользовательских изменений.
2. Проверка лицензий и контентных ссылок, EditMode/PlayMode tests по scope.
3. Сборка в отдельный каталог, лог и manifest артефактов; выходной код и реальные ошибки.
4. Smoke test standalone: launch, new seed, pause, controls, save/load, exit, reload, audio/settings, offline mode в заявленных условиях.
5. Упаковка, хеш, release notes, список известных ограничений.
6. Steam test branch/depot при наличии доступа; clean install, update и откат протестированной версии. Не публиковать автоматически без явного разрешения.

## Версии и данные
Version display и build ID должны однозначно определять сборку; SemVer-кандидат для продукта, независимые версии save/content/generator. Демо и 1.0 используют отдельные save namespaces до подтверждённой совместимости. Не перезаписывать пользовательские saves при downgrade. Проверить путь persistentDataPath, резервные копии, повреждённый файл и миграции. Не включать реальные личные данные в crash reports. Steam Cloud — не обязательство MVP.

## Release gate
RELEASE_CHECKLIST и QA_PLAYTEST определяют go/no-go. Build report: commit, version, platform, start/end, success/fail, tests PASS/FAIL/NOT RUN, output size, known issues, manual steps. При отказе релиза — сохранить предыдущий стабильный build, описать несовместимости и вернуть проверенную ветку. Убедиться, что rollback бинарника не повреждает новые saves. Steamworks: https://partner.steamgames.com/doc/sdk/upload ; https://partner.steamgames.com/doc/store/releasing . Сверить актуальные инструкции перед использованием. Реальная сборка сейчас NOT RUN.
