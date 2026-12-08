# Внеплановый прототип: размещение мебели

08.12.2026 · Ограниченный доменный срез по запросу владельца. Это не выполнение и не закрытие Task 069.

## Дизайн-источник

- `GDD.md` §8.1 описывает Build & Buy: сеточное размещение, поворот, покупку/перемещение, проверки границ и коллизий; §8.4 описывает режим обустройства дома.
- `HOUSING_BUILD.md` §3–5 детализирует preview, подтверждение, отмену и ограничения проходов.
- В GDD уже есть достаточное описание; GDD не изменялся.

## Изменения

- Добавлены `RoomFurnitureLayout` и `FurniturePlacement` в `LifeSim.Domain.Housing`.
- Размеры floor-предметов из `ItemDefinition` округляются вверх до ячеек заданной сетки; поворот учитывает кратность 90°.
- Preview-проверка не меняет layout; размещение допускается только внутри комнаты и без пересечения с уже добавленной мебелью. Отказ не меняет состояние.
- Тесты покрывают округление footprint, preview без commit, границы комнаты, пересечения, поворот, несовпадение сетки, неверный угол и размещение вплотную.

## Проверки

- Compile: `PASS`. `dotnet build Assets\_Project\Tests\EditMode\LifeSim.EditModeTests.gen.csproj --verbosity minimal` completed with 0 warnings and 0 errors; this compiles the generated test assembly but does not execute Unity tests.
- EditMode: `NOT RUN`. Попытка `unity test C:\_DiskE\Projects\Unity\EveryLifeIsDifferent --mode EditMode --filter LifeSim.Tests.FurniturePlacementTests --output Temp\BuildPlacementTests-20261208.xml --format json` завершилась с кодом 6 (`COMMAND_FAILED`): проект открыт в Unity Editor, PID 36644. Editor не закрывался.
- PlayMode and Unity Console status: `NOT RUN`.

## Ограничения и следующий шаг

- Это только доменная проверка сеточного footprint, не полноценный Build Mode. Нет отображаемого ghost-preview, ввода/каталога UI, NavMesh/access/door clearance, покупки/продажи, перемещения уже размещённого предмета, паузы и сохранения.
- Task 069 остаётся открытой: зависимости 068 (интерьеры) и 020 (сохранения) ещё не выполнены. Перед интеграцией нужно запустить тесты в редакторе после того, как пользовательская сессия Editor будет безопасно доступна; затем отдельно подключить проверку проходов к реальной комнате.