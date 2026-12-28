# Task 089 — VFX

## Прочитано

- `AGENTS.md`, `Docs/AGENTS.md`, `Docs/README.md`, `Docs/Docs/DOCUMENT_INDEX.md`, `Docs/Tasks.md §14`, `Docs/Docs/PROJECT_STATUS.md`.
- `Docs/Docs/AUDIO_VFX.md §4`, `Docs/Docs/PROJECT_STRUCTURE.md §0`, `Docs/Docs/CODE_CONVENTIONS.md` (`Основные соглашения`, `UI и конфигурации`), `Docs/Docs/SCENES_PREFABS.md` (`Сцены`, `Жизненный цикл`, `Иерархия городской сцены`), `Docs/Docs/TESTING.md`.

## Результат

`PASS` по acceptance: циклический action VFX удаляется при отмене, эффекты не создаются при `Reduced Motion`, подсветка объекта появляется при открытии action menu и очищается при его закрытии. Все эффекты — presentation-only Unity Particle Systems; simulation state не изменяется.

## Реализация

- Добавлен `ActionVfxPresenter` в Presentation и зарегистрирован в `InteractionPrototypeScope`; он слушает `ActionService.ExecutionChanged`, восстанавливает только активные presentation loops и очищает их при завершении/отмене действия, отключении компонента и unload сцены.
- Поддерживаются пар для приготовления и душа, вода для душа, пыль для уборки, world-space кольцо выделения, heart icon при завершённом `eat` и мягкий accent при `prepare_food`.
- Эффекты используют встроенный Unity Particle System и URP particle shader; нет новых пакетов, VFX Graph или импортированных VFX assets. `GameSettings.ReducedMotion` отключает action/transient effects; игровые часы на паузе приостанавливают particle systems.
- `InteractionHudView.MenuClosed` сообщает закрытие меню, `InteractionController` создаёт и очищает target highlight; runtime input и симуляционные правила не менялись.

## Изменённые области

- Runtime: `Assets/_Project/Runtime/Presentation/Vfx/ActionVfxPresenter.cs`, `InteractionController.cs`, `InteractionHudView.cs`, `InteractionPrototypeScope.cs` и соответствующий Presentation asmdef.
- Tests: `ActionVfxPresenterTests.cs` и audio/VFX lifecycle cases в `InteractionPrototypePlayTests.cs`; `SettingsPlayTests.cs` задаёт Escape как однокадровый Input System tap для стабильной проверки route return.
- Docs: `Tasks.md`, `PROJECT_STATUS.md`, `IMPLEMENTATION_STATUS.md`, `TESTING.md`, `DOCUMENT_INDEX.md` и этот отчёт.

## Проверки

- `PASS` — `ActionVfxPresenterTests`: 9/9 cue mappings.
- `PASS` — полный PlayMode: 124/124, включая отмену/очистку particle systems, reduced-motion и menu highlight material/cleanup.
- `PASS` — `unity recompile`: `up_to_date`, 0 ошибок; VFX не добавил Console errors.
- `FAIL` — полный EditMode: 690/693; три `SharedModularWorldKitTests` failure связаны со staged WorldKit/Sushi data и не затрагивали Task 089.
- `NOT RUN` — ручная visual/camera оценка VFX и standalone build; процедурные эффекты проверены на наличии Particle System/URP material, но кадры не снимались.

Console после полного PlayMode содержит ожидаемые negative-path записи `Missing_Scene_For_Leave_Test`/исключение и один существующий actor NavMesh diagnostic из `InteractionController.UpdateBlend`; ошибок от VFX нет.

## Решения и остаток

- Task 088 по аудиоконтенту остаётся owner-gated; Task 089 не создаёт и не подменяет sound assets.
- Проверки запускались в Editor `7000.0.0b1`; `PROJECT_STATUS.md` и `AGENTS.md` сохраняют прежнюю запись `7000.0.0a23`. Версии проекта/Editor в этой задаче не менялись.
- Рабочая копия содержит staged/unstaged расхождения: `ActionVfxPresenter.cs` имеет `AM` (staged snapshot старше проверенной pause/cleanup версии), `UiShellView.cs` в index ещё содержит Escape callback, возвращавший `Live`, а worktree использует propagation-only callback; `InteractionPrototypePlayTests.cs`, `SettingsPlayTests.cs` и отчёт также имеют staged/unstaged delta. Полный suite проверял worktree; staged snapshot до отдельной сверки не считать проверенным.
- `git diff --cached --check` находит trailing spaces в пустых `m_Name:` Mixer/scene полях и пустых `userData`/asset-bundle meta fields; Unity-generated YAML вручную не редактировался. `git add`, commit, reset и unstage не выполнялись; staged scene changes сохранены.
- Следующие tasks 090–092 заблокированы открытыми зависимостями 068, 077, 074/072; далее по очереди другие пункты также имеют незакрытые зависимости или owner gates, поэтому следующего unblocked task сейчас нет.