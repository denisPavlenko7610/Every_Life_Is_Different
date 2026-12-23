# Task 021 — Gate: игровой день без застреваний

Первичная проверка: 10.12.2026; повторные проверки: 17.12.2026 и 19.12.2026.
Статус: **PARTIAL — стандартная StandaloneWindows64 сборка на registry Pipeline 1.2.0 прошла; Runtime Pipeline-enabled Instrumented-вариант повторно FAIL на компиляции; gameplay Gate не пройдена**.

## Повторная проверка (19.12.2026)

- **PASS** — Editor `recompile`: 0 ошибок после отката экспериментальных изменений Pipeline.
- **PASS** — CoreCLR `StandaloneWindows64`, Development + Instrumented, Runtime Pipeline disabled: Player и Addressables
  build завершились успешно. Артефакт: `Temp/Task021_Standalone_NoRuntimePipeline.exe`; финальная Console
  `compilationFailed=false`, `consoleErrors=0`.
- **HISTORICAL FAIL** — сборка с Runtime Pipeline enabled и managed-code variant `Instrumented` на Unity `7000.0.0b2` / Pipeline `1.2.0`: 55 Player compile errors
  в `IlInterpreter` (`UnityPipeline` и `System.Reflection.Metadata` не найдены); Addressables `SBP ErrorError` —
  downstream. Это воспроизведено на исходных файлах package; эксперименты с asmdef/importer откатаны.
- **PASS** — временные Standalone define/managed-code variant восстановлены; Runtime Pipeline Development/Release
  выключен, `ProjectSettings.asset` возвращён к исходным пустым overrides.
- **NOT RUN** — игровой день в Player, сценарий A, метрики/сверка `Parameters.csv` и Q06; Gate остаётся не пройдена.

## Проверка registry source после удаления embedded package (19.12.2026)

- **PASS** — `Packages/com.unity.pipeline` отсутствует; `Packages/manifest.json` и `packages-lock.json` разрешают
  `com.unity.pipeline` версии `1.2.0` из `https://packages.unity.com`; Editor загрузил пакет из
  `Library/PackageCache/com.unity.pipeline@e6fdfce1aed4`.
- **PASS** — команда `unity build --target StandaloneWindows64` без явной конфигурации Runtime Pipeline или
  `ManagedCodeVariant.Instrumented` завершилась через открытый Editor: `build_db21b970b1a3`, `Succeeded`,
  `totalErrors=0`, `totalWarnings=10`, 80.159 с. Player размером 210,947,565 байт:
  `Temp/Task021_RegistrySource_20261219_1620.exe`.
- **PASS** — после build `compiling=false`, `compilationFailed=false`, `consoleErrors=0`; `ProjectSettings.asset` не имеет
  diff. Сгенерированные Addressables state/link files восстановлены/удалены.
- **FAIL** — повторная Development `StandaloneWindows64` сборка с Runtime Pipeline enabled и
  `ManagedCodeVariant.Instrumented` на registry Pipeline `1.2.0`: `build_2dfd8e029145` завершился ошибкой Player C#
  compilation — 55 ошибок `IlInterpreter` (`UnityPipeline` и типы `System.Reflection.Metadata` не найдены); ошибка
  Addressables `SBP ErrorError` на `BuildPlayerProcessor.PrepareForBuild` последовала downstream.
- **PASS** — временные Standalone настройки восстановлены: Runtime Pipeline Development/Release выключен, scripting
  defines пусты, managed-code variant `Release`; `ProjectSettings.asset` без diff. Editor `ready`, `compiling=false`,
  `compilationFailed=false`, `consoleErrors=0`.
- **NOT RUN** — игровой день, scenario A, метрики, сверка `Parameters.csv` и Q06. Полный Gate Task 021 остаётся открытой.

## Историческое локальное исправление Player-компиляции (19.12.2026; embedded package удалён)

- В `Packages/com.unity.pipeline/Runtime/IlInterpreter/Unity.Pipeline.IlInterpreter.asmdef` включены явные ссылки на
  bundled `UnityPipeline.System.Collections.Immutable.dll`, `UnityPipeline.System.Runtime.CompilerServices.Unsafe.dll` и
  `UnityPipeline.System.Reflection.Metadata.dll`.
- **PASS** — Development `StandaloneWindows64` с Runtime Pipeline enabled: build `build_59b3c80a41a4` завершился
  `Succeeded`, `totalErrors=0`, 10 warnings; Addressables build завершён. Player: `Temp/Task021_RuntimePipelineFix_20261219_1507.exe`.
- **PASS** — после восстановления временных настроек Editor recompile завершился без ошибок; Console:
  `compilationFailed=false`, `compiling=false`, `consoleErrors=0`. `connect-with-profiler=false`, Standalone define пуст.
- Это была временная проверка embedded override; по просьбе владельца папка embedded package, его Git-трекинг и
  исключение `.gitignore` удалены, поэтому локальная правка больше не является частью текущего решения.
- **NOT RUN** — игровой день, scenario A, метрики, сверка `Parameters.csv` и Q06; Task 021 остаётся открытой.
- **AUD-02 (23.12.2026):** копия снова оказалась в Git (коммит `81f7a713`) и повторно удалена; отличалась от registry `1.2.0` только этим `.asmdef`.

## Повторная проверка (17.12.2026)

- **PASS** — Unity Editor compile check: 0 ошибок; 15 предупреждений.
- **FAIL** — `StandaloneWindows64`, `Development`, Runtime Pipeline enabled, `ManagedCodeVariant.Instrumented`: player script compilation падает в `com.unity.pipeline@1.1.0` (`UnityPipeline` не найден в `HostBinding.cs`/`VmEngine.cs`; типы `System.Reflection.Metadata` не найдены в `ScriptInterpreter.cs`). Сборка остановилась на `PrepareForBuild`; `SBP ErrorError` Addressables — последующая ошибка; `.exe` не создан.
- **PASS** — временные настройки восстановлены: Runtime Pipeline выключен для Development/Release, Standalone variant `Release`, defines пусты для Standalone/Android/Server/WebGL; `ProjectSettings.asset` без diff.
- **NOT RUN** — игровой день в Player, сценарий A, метрики и Q06: Player не собран.
- Pipeline registry сообщает `1.1.0` как latest; доступны только `1.1.0`, `1.0.1` и `1.0.0`.

## Результаты первичной проверки (10.12.2026)

- **PASS** — PlayMode `InteractionPrototypePlayTests`: 12/12.
- **PASS** — PlayMode `CharacterMoverPlayTests`: 10/10; проверки отказов навигации, отмены движения и восстановления.
- **PASS** — dry-run сборки `StandaloneWindows64` для сцены `InteractionPrototype`.
- **FAIL** — Development Player с включённым Runtime Pipeline и managed-code variant `Instrumented` не собрался: 49 ошибок компиляции в runtime-коде пакета `com.unity.pipeline@1.0.1` (недоступные ссылки на `UnityPipeline`/`MetadataReader` в `IlInterpreter`).
- **PASS** — после проверки Runtime Pipeline выключен для Development и Release; defines пусты для Standalone, Android, Server и WebGL; Standalone variant возвращён к `Release`; `ProjectSettings.asset` восстановлен без диффа от исходного состояния.
- **PASS** — финальная Console: `compilationFailed=false`, `consoleErrors=0`; новых записей уровня error после сохранённого cursor нет.

## NOT RUN (первичная проверка)

- Полный игровой день в standalone Player, включая проверку неотменяемых действий и застреваний.
- Замеры длительностей действий, скорости ходьбы, расхода потребностей и времени пути дом–улица; сравнение с `Parameters.csv`.
- Решение Q06 в `DECISIONS.md` — данных полного прогона нет.
- Сценарий производительности A (квартира и два персонажа) и его метрики.

## Первичный блокер и дальнейший шаг

Первичная проверка проводилась на Unity `7000.0.0a23` с `com.unity.pipeline@1.0.1`; её ошибка описана выше как исторический результат. Повторный запуск на одобренных Unity `7000.0.0b1` и Pipeline `1.1.0` также не прошёл; package cache не изменялся.

Registry Pipeline `1.2.0` прошёл стандартную `StandaloneWindows64` сборку без ошибок; эта проверка не включает явно
Runtime Pipeline или `ManagedCodeVariant.Instrumented` и не опровергает прежний failure в том режиме. Полный Gate остаётся
открытым до runtime-enabled Instrumented-сборки, игрового дня и остальных acceptance checks. Зависимость Task 019
закрыта; waiver не применялся. Task 022 была выполнена отдельно по разрешению владельца пропустить Gate, что не меняет
статус Gate.