# Сборочный конвейер Unity: Development, Demo, Full
v0.4 · уточняет BUILD_RELEASE. Не создаёт рабочий CI или Unity scripts; точный API выбрать после инспекции Unity.

## Конфигурации
| Profile | Edition | Development build | Steam integration | Output |
|---|---|---|---|---|
| Windows_Development | Full test | Да | Fake/offline | Builds/Dev/ |
| Windows_Demo_Test | Demo | Да | Fake/offline | Builds/DemoTest/ |
| Windows_Demo_Steam | Demo | Нет | Demo App ID | Builds/Steam/Demo/ |
| Windows_Full_Steam | Full | Нет | Full App ID | Builds/Steam/Full/ |
Windows x64. Version, scripting backend, stripping, render settings — выбрать на основе реального проекта. IL2CPP/Mono не переключать автоматически. Build Profiles Unity 6+ поддерживают отдельные сцены/defines; см. https://docs.unity3d.com/6000.0/Documentation/Manual/build-profiles.html . Для старой версии использовать поддерживаемый BuildPipeline API с явным списком сцен; не апгрейдить движок ради этого.

Текущее состояние (AUD-26, 28.12.2026): `ENABLE_RUNTIME_PIPELINE_DEV` не хранится в настройках проекта; `EditorToolAssemblyFilter` убирает MCP из любого Player и Pipeline из релизного.

## Единая точка сборки
Будущий Editor build entrypoint (имя условное) `LifeSim.Editor.Build.BuildEntryPoint.Run`. Menu commands: Build Development, Build Demo Test, Build Steam Demo, Build Steam Full. Тот же entrypoint для batchmode. Build Profile window сама по себе может не вызывать custom build scripts; обязательные проверки должны выполняться и для прямого Unity build через подходящие callbacks, либо запрещать shipping build без validated context. Проверить exact API в установленной версии. Не подменять профиль/asset references в рабочем проекте с риском dirty state; использовать явные конфигурации и изолированную рабочую копию; если временная мутация необходима — restore in finally и проверка git diff.

Pipeline:
1. Проверить Unity version, target support, locked package versions, clean release commit (локальный dev может dirty), edition config/profile match, App IDs при Steam build.
2. Validate catalog, licensing, scene refs, localization, forbidden dependencies, debug settings, save migration fixtures.
3. Run tests в отдельных шагах и сохранить XML/log. Не считать exit code без проверки результатов достаточным.
4. Сборка в новый staging directory вне Assets; не чистить произвольный путь и не стирать предыдущую успешную сборку. Проверить целевой путь внутри одобренного Builds root.
5. Check BuildReport, errors, scene list, packed assets/dependencies, size. Проверить, что нет prototype scenes, test tools, FullOnly content (кроме явно shared), raw art ZIP, secrets, steam_appid.txt dev file, editor-only files. Не полагаться только на имя папки или symbol.
6. Smoke test standalone, затем promote staging to versioned output; хранить предыдущую проверенную сборку. Upload — отдельная команда, release — отдельно вручную.

## CLI и версии
Пример будущего вызова после реализации entrypoint, не рабочая команда сегодня:
```
<UnityExe> -batchmode -quit -projectPath <project> \
  -executeMethod LifeSim.Editor.Build.BuildEntryPoint.Run \
  -lifeSimEdition Demo -lifeSimTarget Steam -logFile <log>
```
На Windows синтаксис переноса строк зависит от shell. Парсить явные параметры, reject unknown/missing values, вернуть nonzero при ошибке. Не хранить секреты в command line args/log. Build manifest: edition, target, productVersion, commit, UnityVersion, generatorVersion, contentVersion, saveSchemaVersion, scene list, appId, artifact hashes, timestamp, test result; не включать пользовательские пути и секреты в публичный manifest. Не обещать побитовую воспроизводимость Unity builds — цель повторяемая конфигурация и проверяемый состав.

## Release branch и hotfix
main остаётся общей базой, short feature branches, optional release/demo branch только для стабилизации текущего релиза. Bugfix общего ядра в main, затем контролируемый backport, не развивать отдельный demo fork. Tag demo-v0.x.y / v1.x.y, build metadata. Rollback бинарника проверять с saves более новой схемы, не допускать downgrade overwrite. Steam IDs, branch names и depot IDs не выдумывать.

## Acceptance
Две сборки из одного commit: отдельные artifacts, правильный edition/scene/catalog/app ID, Dev tools absent в shipping. Повторный build не меняет source files/asset GUID. Offline smoke test: new seed, time, interaction, pause, save/load, end demo, Full continuation. Проверить clean install и update. Любой failed test/build блокирует upload. Unity tests и builds сейчас NOT RUN.
