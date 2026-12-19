# Save, load and persistence

0.2 · уточняет ARCHITECTURE. С первого сохраняемого состояния, не ждать конца проекта. Офлайн, локальные слоты. Steam Cloud — отдельное решение после проверки.

## 1. Контракт сохранения

Snapshot — авторитетное состояние мира в безопасной границе тика. Seed нужен для идентификации и воспроизводимости стартовых условий, но недостаточен для восстановления текущей жизни. Header: schemaVersion, generatorVersion, contentVersion, buildVersion, seed, saveId, gameTick, display metadata. Полный список — цель будущих систем; snapshot расширяется вместе с владельцами состояния из §7. Будущие RNG streams, skills/goals, households, applications/contracts, agreements, scheduled opportunities, director cooldowns и pending payments добавляются вместе с их владельцами. Derived read models (feed, UI, portrait) пересоздаются из сохранённых facts/statuses, если они не содержат отдельного user state; unread/filter state при необходимости отдельно. Presentation transient data не сохраняется.

Не сериализовать сцены или MonoBehaviour целиком. Stable IDs и DTO, explicit mapping, versioned typed payloads. JSON на старте, без универсальной системы polymorphic reflection; используемый serializer должен быть совместим с установленным Unity/IL2CPP, проверка в фактическом билде. Не сериализовать ссылки UnityEngine.Object, delegates, async tasks, cancellation tokens. Settings отдельно: язык, audio, graphics, bindings. Не сохранять пользовательские секреты.

## 2. Надёжная запись

Capture snapshot на границе тика после завершения commit. Не читать изменяемые списки параллельно с симуляцией. Сериализация/IO может быть асинхронной после immutable copy, но не обязана на MVP. Записать tmp в той же директории, flush/закрыть, проверить возможность чтения и schema, затем заменить основной файл атомарно где поддерживается. Сохранить previous valid backup; при ошибке не удалять предыдущий файл. При unsupported atomic replace — явная безопасная стратегия с backup и тестами на целевой платформе. Не обещать устойчивость к каждому типу сбоя питания без реальных проверок. Один writer per slot, autosave coalescing; не запускать десятки конкурирующих записей.

Предлагаемая структура под Application.persistentDataPath: Saves/<slotId>/world.json, world.bak, временный файл, manifest (или метаданные в header). Не использовать пользовательское имя как путь. Безопасные идентификаторы, bounded read, защита от path traversal, валидация неизвестного JSON и лимитов. Save metadata для списка слотов не должна быть источником правды для домена.

## 3. Load

Прочитать → проверить размер/schema → migrate copy → проверить IDs и ссылки/инварианты → построить новое domain state → восстановить таймеры и RNG → создать presentation → только затем заменить текущую сессию. При ошибке оставить предыдущую сессию или показать понятное сообщение с предложением backup. Не пересоздавать мир по seed вместо восстановления. Не генерировать новые факты при построении UI, не выплачивать зарплату повторно, не повторять награды и уведомления от старых фактов. Scene loading не является commit игрового действия.

Task 020 реализует первую часть этого порядка: `SaveSlotStore.Load` возвращает проверенный DTO, `GameSession.TryCreateFromSnapshot` строит новую, при загрузке приостановленную сессию. Текущая сессия не передаётся хранилищу и не меняется при ошибке; замена через GameFlow/presentation и UI слотов пока не подключены. До замены UI должен получить успешный новый `GameSession`.

## 4. Незавершённые действия

Раннее предложение о безопасной отмене уступило решению владельца D22: текущее бытовое действие продолжается после загрузки. Task 020 сохраняет его стадию, elapsed/performed ticks, effect payload, уже доставленные эффекты, commit ledger и reservation data; это покрыто тестом продолжения. Будущие действия с невосстановимым таймером или договором должны объявить собственную typed policy и тестироваться отдельно. Точный кадр Animator не восстанавливается. Не связывать транзакции с завершением анимации.

## 5. Миграции и совместимость

Каждая несовместимая schema требует миграции N→N+1 с тестовой fixture. Отдельно generator/content version. Не запускать миграцию поверх единственной копии. Неизвестный обязательный definition → понятная ошибка или заранее предусмотренный fallback (например декоративный placeholder), не удалять жильё/персонажа молча. Для удалённых optional предметов — согласованная компенсация после тестирования. Не обещать совместимость всех прототипных save; явно обозначать breaking builds. Демо → full: перенос только после подтверждённой совместимости и проверки Steam app/save path, не обещать заранее.

## 6. Acceptance

Roundtrip snapshot canonical equality, независимые RNG states, paused load, 100 раз save/load без роста дубликатов, corrupt/truncated file → backup, несовместимая версия → сообщение, миграция fixture, недоступный диск → предыдущая запись жива. Прерывание на разных стадиях записи имитировать тестами. Проверить сохранение между двумя кандидатами на работу, после частичной оплаты/действия, перед дедлайном обещания, после отмены встречи. ×1/×10 не меняет доменный результат при одинаковом входе. Не удалять старые причины из event graph до определения безопасной compaction policy.

## 7. Владельцы состояния и план восстановления (TASK-000, 08.12.2026)

Статус: базовая save-инфраструктура v1 реализована в Task 020 (09.12.2026); текущая schema — v4 после Task 046 (11.12.2026). Снимки — сериализуемые DTO, хранилище — `Runtime/Infrastructure/Persistence`, агрегаты не содержат Unity-ссылок. `SaveSlotStore` пишет `world.tmp`, проверяет повторным чтением и восстановлением доменной сессии, затем заменяет `world.json`; предыдущий валидный файл становится `world.bak`. На Windows `File.Replace` проверен интеграционным EditMode-тестом. Если атомарная замена недоступна или завершается ошибкой, операция возвращает typed-отказ, не удаляя старый основной файл. Максимальный размер файла при чтении — 8 MiB; slot ID допускает только ASCII-буквы, цифры, `-` и `_`. D22 (действие продолжается после загрузки) исполнено.

| Состояние | Владелец | Что сохранять | Примечание |
|---|---|---|---|
| Время | `GameClock` | стартовый тик/эпоха, лимит, текущий тик, скорость, прогресс, ожидающие и отброшенные тики | владельцы паузы не сохраняются; при загрузке добавляется `save.load`, мир стартует на паузе |
| Персонажи и потребности | `CharacterRegistry` / `NeedsState` | id, управление, id счёта, единицы потребностей, комфорт, логическая позиция и флаг её наличия | порядок по id восстанавливается сортировкой; старые snapshots без позиции читаются как `HasPosition=false` |
| Отношения | `GameSession.Relationships` | directed edges, внутренние метрики, last-contact game tick, last interaction ID и repeat counter | отсутствие edge означает «незнакомы», нулевой edge — нейтральное отношение; статусы выводятся позже из facts, не сохраняются в edge |
| Факты мира | `GameSession.WorldFacts` | id, game tick, type, payload ID, participants, visibility, shareability | immutable after registration; references use stable fact IDs |
| Знания | `GameSession.Knowledge` | actor/fact IDs, source, source actor, learned tick, reliability, shareability | отдельный access entry на actor; private fact передаётся только разрешённым channel |
| Память | `GameSession.Memory` | actor/fact IDs, created tick, importance, decay per tick | текущая значимость вычисляется по игровым тикам при чтении, не по кадрам |
| Исполнения | `ActionService` | счётчик `exec.N`, команда, стадия, тики стадии/действия/маршрута, polyline и базовая скорость, payload и доставленные единицы эффектов, список зафиксированных run | слоты восстанавливаются из исполнений (владелец резерва — `ExecutionId`); legacy JSON без маршрута загружается с `HasTravelRoute=false` и без синтеза пути |
| Очередь | `ActionQueueService` | элементы по актёрам и их ID, источник, режим автономии, тики кулдауна, предупреждённые потребности, `SlotWaitStartedAtTick` | порядок элементов и игровой тик начала ожидания сохраняются; отсутствующее поле старого JSON читается как 0; срок ожидания вычисляется по таймауту `ActionService` |
| Деньги | `Ledger` | счета, балансы в minor units, транзакции с их id | повтор операции по id уже идемпотентен |
| Запасы и готовка | `Pantry` / `FoodStock` / `KitchenService` | запасы, переносимая еда, активные `CookingRun` и прогресс; резервы ингредиентов выводятся из runs | неизвестные food/recipe IDs отклоняются |
| Сцена | `WorldObjectRegistry` | стабильные ID экземпляров/определений, слоты и логическая approach position; `FurnitureMoveService` обновляет anchor, который входит в snapshot | scene transform, `GameObject` и cell placements `RoomFurnitureLayout` не сохраняются; visual Build & Buy/layout restore не подключены; legacy JSON без anchor читается как `HasApproachPosition=false` |

Порядок восстановления: каталог → часы → персонажи, потребности и логические позиции → отношения → world facts → knowledge → memory → ledger → объекты мира и их approach positions → запасы → кухня (резервы из активных runs) → исполнения (маршрут и резервы слотов) → очередь → привязка представлений к исполнениям. Schema 0→1, 1→2, 2→3 и 3→4 migration runner имеют отдельные fixture tests; переход 2→3 создаёт пустой `RelationshipServiceSnapshot`, переход 3→4 — пустые facts/knowledge/memory snapshots; текущая schema — 4. `generatorVersion` и `contentVersion` сравниваются отдельно с текущими версиями, неизвестный обязательный ID отклоняет загрузку. Ограничения: потоков RNG пока нет (seed сохраняется только как metadata); `CaptureSnapshot` — синхронный вызов, вызывающая сторона обязана вызывать его на главном потоке вне шага мира; UI/GameFlow swap, autosave coalescing, standalone/IL2CPP build и сцена после загрузки не проверены.
