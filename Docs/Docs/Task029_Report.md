# Task 029 — Инструменты отладки v1

**Статус: PASS по acceptance Task 029.** Реализован Editor-only read-only UI Toolkit debugger для NPC и действий; диагностический history включён только под `UNITY_EDITOR` и не входит в Player assemblies.

## Реализация

- `SimulationDebuggerWindow` открывается из `LifeSim/Debug/Simulation Debugger`, переключает NPC Inspector и Action Debugger, выбирает персонажа и обновляет отображение с периодом 500 ms.
- NPC Inspector показывает имя/ID/control, пять потребностей и comfort, активное действие и utility decision с кандидатами, score, компонентами оценки и rejection reason. Если активная session не содержит NPC, панель отображает явный empty state.
- Action Debugger показывает текущую стадию, elapsed/perform ticks, цель и владельцев reservation; также показывает последнюю ошибку/rejection и последнее успешное действие с travel/action ticks.
- `ActionServiceDebugRecord` хранит только последний результат каждого вида на actor в памяти `ActionService`; записи не меняют simulation state и не входят в save snapshot. Результат rejected Submit сохраняется без создания `ActionExecution`; terminal `Completed`/`Failed` фиксируется при retire.
- Окно и connection к session находятся в `Assets/_Project/Editor`; `InteractionPrototypeScope.DebugSession` и debug-history API доступны только в `UNITY_EDITOR`. Runtime/Player build не проверялся.

## Проверки

| Критерий | Результат | Evidence |
|---|---|---|
| Current stage и elapsed прогресс доступны для отображения | PASS | `ActionServiceDebugHistoryTests.CompletedActionIsRecordedAsLastSuccessWithElapsedTicks` проверяет `Approach` → `Perform`, 79 из 80 ticks и completion |
| Причина Submit rejection и terminal failure записывается | PASS | `ActionServiceDebugHistoryTests.RejectedSubmissionAndTerminalFailureAreRecordedWithoutChangingOtherState` проверяет `UnknownAction`, сохранение текущего action и terminal `Unreachable` |
| Последнее успешное действие | PASS | Тот же focused suite проверяет outcome, execution ID, elapsed/travel/action ticks |
| Живая UI привязка | PASS | `Temp/Task029LiveProbe.cs` вернул `1`; `Temp/Task029-Action-Final.png` визуально показывает actor `actor.a`, `UnknownAction`, released reservation и отсутствие active action/effects. Probe после проверки удалён |
| Полная EditMode suite | PASS | 606/606, 0 failed/skipped/inconclusive, 3.85 s |
| Компиляция и Console | PASS | `unity recompile`: `up_to_date`, 0 ошибок/предупреждений; Console cursor 425: 0 новых errors/warnings, `compilationFailed=false` |
| EditorWindow layout | PASS с ограничением темы | `Temp/Task029-Npc-Final-5.png` показывает toolbar и empty state; `resolvedStyle` для root и `.debugger-root` — `RGBA(0.067, 0.090, 0.114, 1.000)`, размер около 600×500, но capture отображает серый фон Editor. Дальнейшая визуальная проверка цвета — NOT RUN после ограниченных theme passes |

Focused test: `ActionServiceDebugHistoryTests` 2/2. Ручная проверка была выполнена в Play Mode с существующей prototype session; auto-tick и Run In Background после неё возвращены в `false`, Play Mode остановлен.

## Ограничения

- В текущем `InteractionPrototypeScope` доступен только Player actor, поэтому live NPC needs/utility breakdown не проверялся; NPC Inspector показывает корректный empty state. Данные и форматтер utility кандидатов реализованы, но требуют сцены/сессии с зарегистрированным NPC.
- Live rejection capture подтверждает reason-панель, но в этой session не было active action для live capture stage; активная стадия и progress проверены focused EditMode regression test.
- USS computed background остаётся тёмным, однако EditorWindow capture показывает серую подложку. Это ограничение визуальной проверки оставлено явно, без утверждения о подтверждённой палитре.
- Отдельная Player build проверка и Task 083 проверки dev-only marker не выполнялись; окно целиком в `Editor` folder, API guarded by `UNITY_EDITOR`.

## Изменённые файлы

- `Assets/_Project/Editor/Debugging/SimulationDebuggerWindow.cs`, `SimulationDebuggerWindow.uxml`, `SimulationDebuggerWindow.uss`.
- `Assets/_Project/Runtime/Gameplay/Actions/ActionService.cs`, `Assets/_Project/Runtime/Bootstrap/InteractionPrototypeScope.cs`.
- `Assets/_Project/Tests/EditMode/ActionServiceDebugHistoryTests.cs`.
- `Docs/Tasks.md`; `Docs/Docs/INTERACTIONS.md`, `TESTING.md`, `IMPLEMENTATION_STATUS.md`, `PROJECT_STATUS.md`, `DOCUMENT_INDEX.md`, этот отчёт.
- `Temp/restore/ActionService.cs` и `Temp/restore/InteractionPrototypeScope.cs` — временные pre-edit restore copies, Unity не импортирует `Temp/`.

## Документы и разделы, прочитанные для задачи

- `Docs/README.md`, `Docs/Docs/DOCUMENT_INDEX.md`, `Docs/Tasks.md` — Task 029, Task 030 и зависимости Task 044.
- `Docs/Docs/ARCHITECTURE.md` — «Инструменты»; `Docs/Docs/INTERACTIONS.md` — «Acceptance»; `Docs/Docs/PROJECT_STRUCTURE.md` — §0.
- `Docs/Docs/TESTING.md`, `IMPLEMENTATION_STATUS.md`, `PROJECT_STATUS.md` — процедуры тестирования и проектные статусы.
- Unity UI guidance: `create-ui/SKILL.md`, `references/uitk-skill.md`, `references/ui-visual-design.md`, `references/uitk-testing.md`, `references/unity-cli-commands.md`.
- Unity 7.0 USS documentation: `USS properties reference` и `Create USS variables` (`7000.0`).

## Следующая задача

Зависимости Task 025/026 закрыты, однако по текущему порядку `Docs/Tasks.md` сначала требуется PASS Gate 021. После этого Task 030 предусматривает 7 дней визуального и 30 дней headless прогона; оба прогона и метрики пока NOT RUN, а для визуальной части нужен доступный live Editor. Задачи 031–043 зависят от этой цепочки. Task 022 была выполнена отдельно по разрешению владельца пропустить Gate 021 (`Task021_Report.md`); это не означает PASS Gate 021. Relationship status projection остаётся связана с event graph Task 047 по D38.