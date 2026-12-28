# Task 027 — Симуляция вне камеры

**Статус: PASS (целевые автоматические acceptance checks).** После корректировки `NavMeshAgent.Warp` и agent type в character prefabs прошли актуальные route, AI travel-cost, save/load, view-rebind и compile проверки. Ручная визуальная проверка сцены не выполнялась; расширенный PlayMode fixture имеет два отдельных failure, описанных ниже.

## Контракт и реализация

- `CharacterState` хранит логическую позицию; `WorldObjectRegistry` сохраняет approach position.
- `NavMeshTravelRouteProvider` передаёт в Gameplay полную NavMesh polyline и базовую скорость `NavMeshAgent`; `TravelRoute` вычисляет длительность и позицию по игровым тикам.
- `ActionService` продвигает маршрут и позицию, автоматически начинает `Perform` по прибытию и сохраняет route progress; `NpcUtilityPlanner` использует ту же длительность пути в `TimeCost`.
- `CharacterViewFactory` размещает новый `NavMeshAgent` на сетке до регистрации route provider; `CharacterView` связывает существующую стадию/прогресс действия с target/slot anchor при создании.
- Post-Warp проверки подтвердили автоматическое завершение маршрута, сохранение позиции/progress и rebind view к действующему `Perform` без повторной команды.

## Приёмка и проверка

| Критерий | Результат | Проверка |
|---|---|---|
| Внекамерный action продвигается логическим маршрутом и завершается один раз | PASS | `ActionTravelTests` 3/3; `ActionAutomaticallyArrivesAfterNavMeshTravelTicksAndPreservesProgressPosition` прошёл |
| Travel-time учитывается Utility AI | PASS | `NpcUtilityPlannerTests.Choose_IncludesNavMeshTravelTicksInCandidateTimeCost` 1/1 |
| Позиция и route progress сохраняются | PASS | `SavePersistenceTests.SaveLoad_PreservesActiveTravelRouteAndLogicalPosition` 1/1 |
| View, созданный в середине `Perform`, восстанавливает anchor и progress | PASS | PlayMode `CharacterViewCreatedDuringAction_RestoresAnchorAndProgress` прошёл; проверяет текущий execution, progress и anchor |
| Компиляция после последней правки | PASS | `unity recompile` завершился без compile errors |
| Console после проверок | PASS | `unity command console status` и `console get --since 20 --level error`: 0 Console errors; Editor остановлен, Play Mode не оставлен активным |
| Расширенный PlayMode fixture | FAIL: 16/18 | `CharacterViews_CreateThreeActorsAndDestroyingAViewPreservesItsState` падает на попытке контролировать NPC (`TryControl` разрешает только `CharacterControl.Player`); `OccupiedSlot_IsRejectedWithLocalizedMessage` начинает actorB без зарегистрированного mover, поэтому route provider возвращает отказ. Эти проверки вне целевой приёмки Task 027 и не изменялись |
| Ручная проверка сцены, камеры и ускорения | NOT RUN | Не проводился ручной визуальный smoke-check сцены |

Standalone/IL2CPP build и ручной осмотр позы в сцене не запускались.

Проверки Git: `git diff --check` и `git diff --cached --check` на затронутых tracked paths — **PASS**; новый отчёт визуально проверен.

## Решение владельца

Решение `D37`: источник длины — полный NavMesh-путь; скорость — базовая скорость агента в Unity units/second (при ×1 численно равна units/game tick). Gameplay владеет logical position/route progress; Presentation предоставляет NavMesh-адаптер. Один travel-time используется execution и Utility AI.

## Изменённые файлы

- `Assets/_Project/Runtime/Presentation/Characters/CharacterViewFactory.cs` — Warp view до регистрации route provider (изменение уже присутствовало в staged работе владельца).
- `Assets/_Project/Tests/PlayMode/InteractionPrototypePlayTests.cs` — проверка старта после Warp и соответствия измеренного маршрута execution route (изменение уже присутствовало в staged работе владельца).
- `Assets/_Project/Prefabs/Characters/character_men_casual.prefab`, `character_men_casual_hoodie.prefab`, `character_women_casual.prefab` — `m_AgentTypeID` установлен в `-334000983`, совпадает с NavMesh agent type сцены.
- Документация: `Docs/Tasks.md`, `Docs/Docs/Task027_Report.md`, `PROJECT_STATUS.md`, `IMPLEMENTATION_STATUS.md`, `TESTING.md`, `SIMULATION.md`, `DOCUMENT_INDEX.md`.

## Прочитанные документы и разделы

- `Docs/README.md`, `Docs/Docs/DOCUMENT_INDEX.md` — полностью; `AGENTS.md`, `Docs/AGENTS.md` — инструкции проекта и документации.
- `Docs/Tasks.md` — Task 027; `Docs/Docs/ARCHITECTURE.md` — «Presentation и производительность»; `Docs/Docs/SIMULATION.md` — §§2, 4; `Docs/Docs/FUNCTIONAL_SPEC.md` — F24.
- `Docs/Docs/ACTION_SYSTEM.md` — §§1–7; `SAVE_PERSISTENCE.md` — §7; `PROJECT_STRUCTURE.md` — §0; `TESTING.md`, `IMPLEMENTATION_STATUS.md`, `PROJECT_STATUS.md` — актуальные статусы и процедуры.

## Блокеры и следующий шаг

- Unity Editor `7000.0.0a23` доступен; `unity recompile` и целевые route/AI/save-load/rebind проверки прошли. Существующий Unity test-runner файл `Assets/InitTestScenece75d34b-14a6-4279-9f71-c32f9b25b2a1.unity` и его `.meta` не изменялись.
- Остались ручной визуальный smoke-check и два failure расширенного fixture, перечисленные в таблице; они не блокируют целевую Task 027 acceptance.
- По решению владельца ссылка Task 028 на `008` признана устаревшей; задача закрыта в PASS (см. `Task028_Report.md`). Следующая по очереди — Task 029 `Инструменты отладки v1`.