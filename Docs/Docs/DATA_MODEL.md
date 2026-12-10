# Карта доменных данных

v0.3 · логическая схема, не требование заранее создать C# классы или базы данных. Уточняет ARCHITECTURE, SIMULATION, SAVE_PERSISTENCE. Реализация только по текущему task.

| Сущность | Ключ и главные связи | Инвариант |
|---|---|---|
| WorldState | worldId, seed, version, clock, RNG | Единственное текущее состояние |
| Character | stable characterId; immutable definition (name, appearanceId, traits, values, interests) + mutable state (accountId, needs, skills, homeId, plans) | Definition не меняется во время игры; state сохраняется в DTO и не зависит от Unity view |
| NeedState | characterId + needId, value, lastTick | 0..100 |
| ActionInstance | actionId, actor, target, slot, phase | Один terminal result; commit idempotent |
| InteractionSlot | objectId + slotId, holder | Один владелец |
| RelationshipEdge | sourceId + targetId | Направленная связь |
| Agreement | agreementId, parties, deadline, status | Взаимное согласие и valid transition |
| WorldFact | factId, type, tick, participants, causeIds | Неизменяемый после commit |
| KnowledgeEntry | characterId + factId, source, confidence | Нет глобального всезнания |
| Memory | characterId + factId, importance, appraisal | Субъективная оценка, не изменение факта |
| Account / Transaction | accountId / transactionId, amount | Целые minor units, atomic commit |
| Position / Vacancy | positionId / vacancyId, employer, capacity | Найм не превышает capacity |
| EmploymentContract | contractId, characterId, positionId | Валидный график и статус |
| Building / Unit | buildingId / unitId, capacity, access | Валидные связи и права |
| ItemInstance | itemId, definitionId, owner, placement | Один владелец, одна позиция |
| Household | householdId, occupants, unitId | Не превышает capacity |
| Business | businessId, owner, account, site | Отдельный счёт, фактические сотрудники |
| FeedEntry | entryId, factId, audience, localizationKey | Только допустимые факты |

## Границы definition/state/read model
Definition — проверенный каталог, стабильный ID, неизменяемые правила и ссылки на ресурсы. State — данные конкретной жизни, сохраняемые DTO. Read model — вычисленное представление для UI, отфильтрованное по knowledge. `CharacterView` связывает стабильный actor ID с Unity-компонентами и может быть уничтожен без удаления Character из `GameSession`. Не сохранять derived UI там, где оно однозначно восстанавливается; не использовать его как источник истины. Не привязывать домен к GameObject, Unity InstanceID или локализованному имени. Для content IDs применять соглашения из CONTENT_PIPELINE; конкретный namespace согласовать при реализации.

## Транзакции и порядок
Команда валидирует все затронутые сущности, затем меняет состояние одной логической операцией. Факты появляются после успешного commit. Потребители событий не должны рекурсивно обходить инварианты. Cause IDs относятся к фактам, реально участвовавшим в решении, и ссылаются на более ранние записи в стабильном порядке. Состояния не обязаны быть полностью event-sourced: snapshot является основой восстановления, журнал — значимые факты. Контролировать размер истории и ссылки при compaction.

## Проверка схемы
Неизвестный definitionId, dangling reference, отрицательная capacity, дублирующий ID, цикл причин, незавершённая транзакция — ошибка проверки. Отдельно тестировать schema migration и сохранение pending actions. Версии генератора/контента/схемы независимы. Точные C# типы и поля определяются текущим task и версией языка.
