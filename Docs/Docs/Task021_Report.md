# Task 021 — Gate: игровой день без застреваний

Первичная проверка: 10.12.2026; повторная проверка: 17.12.2026.
Статус: **BLOCKED — Gate не пройдена**.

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

Gate Task 021 остаётся открытой и не пройдена; для повторной сборки нужен исправленный Pipeline runtime package либо отдельно согласованный безопасный workaround. Отдельно Task 019 остаётся указанной зависимостью, owner-skipped и не реализованной; её waiver не запрашивался. Task 022 была выполнена отдельно по разрешению владельца пропустить Gate, что не меняет статус Gate.