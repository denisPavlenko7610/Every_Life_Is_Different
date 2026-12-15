# Task 028 — Headless runner

**Статус: PASS.** Реализован Editor/CLI headless runner на существующем `GameSession` и `SimulationRunner`; по решению владельца ссылка на dependency `008` признана устаревшей и удалена из `Tasks.md` перед выполнением.

## Контракт

- Scenario JSON schema v1 задаёт seed, generator/content version, длительность и скорость, Edition, player/NPC definitions, начальные позиции, world objects, NPC utility weights и упорядоченные команды `SubmitAction`/`CancelAction`.
- Runner запускается без сцены и `MonoBehaviour`, передаёт `GameSession` обычный доменный `GameDataCatalog` и продвигает часы фиксированными шагами через существующий `SimulationRunner`.
- Headless маршрут использует deterministic `straight-line` `ITravelRouteProvider`. Это контрактный proxy для времени поездки, не NavMesh и не доказательство визуальной проходимости.
- JSON report включает конфигурацию и trace; build/Unity/generator/content/save/RNG versions; canonical initial и final SHA-256 fingerprints; PASS/FAIL; отдельный `NOT RUN` для visual verification; completed/failed/cancelled actions, committed effects, discarded ticks, failures, elapsed time и throughput.
- Доступны CLI `unity command simulation run_headless --scenario Tools/Headless/SmokeScenario.json` и Editor menu `LifeSim > Simulation > Run Headless Scenario...`.

## Проверки

| Критерий | Результат | Evidence |
|---|---|---|
| Один seed/config повторяемо даёт initial/final state | PASS | `ThirtyDayRunsHaveStableFingerprintAcrossSeedRepeatsAndSpeeds`: одинаковые initial и final fingerprints для повторных прогонов |
| ×1 и ×10 дают одинаковое доменное состояние | PASS | Тот же test сравнивает final fingerprint при 30 днях ×1 и ×10 |
| Действие завершается единожды и effects не дублируются | PASS | 30-дневный scenario: `CompletedActionCount=1`, `CommittedEffectCount=1`, trace outcome `Completed` |
| Отказы и lifecycle trace | PASS | Отказ `missing_action` даёт FAIL report; trace cancel завершает подход без effect; неупорядоченная команда отклоняется до запуска |
| Полная доступная EditMode suite | PASS | 604/604, 0 failed/skipped/inconclusive, 5.91 s |
| Компиляция и Console | PASS | `unity recompile`: exit 0, `failed=false`, `errors=[]`; Console ground truth: `compilationFailed=false`, 0 errors; 20 warnings остаются (в основном obsolete APIs third-party, также obsolete `FindObjectsByType` и duplicate `using` в проектных тестах) |
| CLI smoke scenario | PASS | 30 дней ×10; `StartTick=480`, `TargetTick=EndTick=43680`, `DiscardedTicks=0`, `Status=PASS`, route model `straight-line`, throughput 282.70 game-days/s |

Целевые тесты: `HeadlessSimulationRunnerTests` 4/4. Команда полного прогона: `unity command test run --mode editor --async-tests true`; verdict получен через `unity command test status`. CLI smoke: `unity command simulation run_headless --scenario Tools/Headless/SmokeScenario.json`. После smoke `unity command console get --since 217 --level error` вернул 0 новых ошибок.

## Что не проверялось

- PlayMode/NavMesh, визуальный smoke-check, standalone build и G02 (100 seed) — `NOT RUN`; это не acceptance Task 028. В JSON `VisualVerificationStatus` явно остаётся `NOT RUN`.
- Runner не делает отдельную генерацию мира: scenario задаёт начальных персонажей и world objects напрямую; random stream version и seed включены в report, но будущие независимые RNG streams остаются незавершённой частью симуляции.

## Изменённые файлы

- `Assets/_Project/Editor/Simulation/HeadlessSimulationScenario.cs`, `HeadlessSimulationRunReport.cs`, `HeadlessSimulationRunner.cs`, `HeadlessSimulationCommands.cs`.
- `Assets/_Project/Tests/EditMode/HeadlessSimulationRunnerTests.cs`.
- `Tools/Headless/SmokeScenario.json`.
- `Docs/Tasks.md`; `Docs/Docs/QA_PLAYTEST.md`, `SIMULATION.md`, `TESTING.md`, `IMPLEMENTATION_STATUS.md`, `PROJECT_STATUS.md`, `DOCUMENT_INDEX.md`, `Task027_Report.md`, этот отчёт.

## Документы и разделы, прочитанные для задачи

- `Docs/README.md`, `Docs/Docs/DOCUMENT_INDEX.md`, `Docs/Tasks.md` — Task 028 и зависимости.
- `Docs/Docs/QA_PLAYTEST.md` — §§1–3; `Docs/Docs/ARCHITECTURE.md` — «Тестирование и инструменты».
- `Docs/Docs/SIMULATION.md` — §2; `Docs/Docs/ACTION_SYSTEM.md` — §§1–7; `Docs/Docs/PROJECT_STRUCTURE.md` — §0.
- `Docs/Docs/TESTING.md`, `IMPLEMENTATION_STATUS.md`, `PROJECT_STATUS.md` — процедуры и текущие статусы.

## Следующая задача

Task 029 «Инструменты отладки v1» — следующая открытая задача по списку; зависимости 024 и 028 выполнены. Перед её началом проверить `Прочитать` и dev-only механизм; остановиться, если спецификация или gate окажутся неоднозначными.