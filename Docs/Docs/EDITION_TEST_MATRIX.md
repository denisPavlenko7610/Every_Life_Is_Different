# Матрица тестов сборок и перехода Demo → Full
v0.4 · тест-план, не выполненные проверки. Дополняет QA_PLAYTEST.

| ID | Приоритет | Сценарий | Ожидание |
|---|---|---|---|
| ED01 | P0 | New demo life, 100 разных seed | Валидные NPC/жильё/доступный доход, нет запрещённых definitions |
| ED02 | P0 | Один seed, два решения | Реальные различия, не фиктивный сценарий |
| ED03 | P0 | Demo tick на границе 10080 минут | Ровно одна финализация, не следующий tick |
| ED04 | P0 | ×10/sleep/fast-forward рядом с cutoff | Не пересекает лимит |
| ED05 | P0 | Pause/menu/real-time clock change | Бюджет игровых минут не меняется |
| ED06 | P0 | Load final demo save | Summary, не дополнительная неделя |
| ED07 | P0 | Save fail at cutoff | Retry, старый snapshot сохранён |
| ED08 | P0 | Full игра после 7 дней | Симуляция продолжается |
| ED09 | P0 | Locked capability через UI и прямую команду | Reject без расходов и событий |
| ED10 | P0 | Full-only refs in demo build | Build fails или явное approved shared exception |
| ED11 | P0 | Demo save → Full mid-week | Сохранены мир, связи, время, состояние |
| ED12 | P0 | Final demo save → Full | Resume без duplicate payment/reward |
| ED13 | P0 | Import twice/corrupt/old save | No overwrite/loss, migration or clear reject |
| ED14 | P0 | Full save → Demo | Reject without mutation |
| ED15 | P0 | Install both apps | Correct edition, isolated namespaces |
| ED16 | P0 | Full and Demo build from same commit | Correct manifests/profile/depot targeting |
| ED17 | P0 | Offline launch, pause, save/load | Works in supported offline configuration |
| ED18 | P1 | Steam overlay unavailable | Nonblocking fallback |
| ED19 | P1 | Demo-only account | No Full install without entitlement |
| ED20 | P0 | Clean install, update, rollback | No broken launch/save corruption |
| ED21 | P1 | Cloud conflict (if enabled) | Explicit conflict policy, no silent loss |
| ED22 | P1 | 10 cycles Menu→World→Menu | No duplicate clock, subscriptions or scene |
| ED23 | P1 | Localized demo summary and CTA | No broken placeholders or hidden NPC secrets |
| ED24 | P0 | Shipping build asset audit | No test/prototype/debug assets, secrets, unverified licensed files |

## Execution
Pure tests: edition policy, minute cutoff, command rejection, canonical migration comparison. PlayMode: session lifecycle, UI/scene transitions, cutoff during sleep, real scene binding. Standalone: actual profile and output, install paths, storage, offline, performance, clean update. Steam test: actual app/depot/ownership/overlay/cloud. Mark each PASS/FAIL/NOT RUN/BLOCKED with commit, edition, seed, environment, steps and evidence. No release with known P0. P1 reviewed individually; optional feature not tested must not be advertised as ready. Do not use Editor play mode as substitute for Steam client validation.
