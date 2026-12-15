# Task 021 — Gate: игровой день без застреваний

Дата проверки: 10.12.2026  
Статус: **BLOCKED — Gate не пройдена**.

## Результаты

- **PASS** — PlayMode `InteractionPrototypePlayTests`: 12/12.
- **PASS** — PlayMode `CharacterMoverPlayTests`: 10/10; проверки отказов навигации, отмены движения и восстановления.
- **PASS** — dry-run сборки `StandaloneWindows64` для сцены `InteractionPrototype`.
- **FAIL** — Development Player с включённым Runtime Pipeline и managed-code variant `Instrumented` не собрался: 49 ошибок компиляции в runtime-коде пакета `com.unity.pipeline@1.0.1` (недоступные ссылки на `UnityPipeline`/`MetadataReader` в `IlInterpreter`).
- **PASS** — после проверки Runtime Pipeline выключен для Development и Release; defines пусты для Standalone, Android, Server и WebGL; Standalone variant возвращён к `Release`; `ProjectSettings.asset` восстановлен без диффа от исходного состояния.
- **PASS** — финальная Console: `compilationFailed=false`, `consoleErrors=0`; новых записей уровня error после сохранённого cursor нет.

## NOT RUN

- Полный игровой день в standalone Player, включая проверку неотменяемых действий и застреваний.
- Замеры длительностей действий, скорости ходьбы, расхода потребностей и времени пути дом–улица; сравнение с `Parameters.csv`.
- Решение Q06 в `DECISIONS.md` — данных полного прогона нет.
- Сценарий производительности A (квартира и два персонажа) и его метрики.

## Блокер и дальнейший шаг

Проверенная версия Unity — `7000.0.0a23`; установлен `com.unity.pipeline@1.0.1`. `unity pipeline list-versions` сообщает `1.0.1` как latest и только `1.0.0` как более старую версию. Обновления пакета для проверки сейчас нет; package cache и исходники пакета не менялись.

Владелец должен либо дождаться исправления пакета, либо отдельно разрешить конкретный проектный workaround. До PASS Gate Task 021 остаётся открытой; Task 022 была выполнена отдельно по разрешению владельца пропустить Gate, что не меняет статус Gate.