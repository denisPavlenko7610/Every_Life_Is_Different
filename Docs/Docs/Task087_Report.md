# Task 087 — Аудиосистема

## Прочитано

- `AGENTS.md`, `Docs/AGENTS.md`, `Docs/README.md`, `Docs/Docs/DOCUMENT_INDEX.md`, `Docs/Tasks.md §14`, `Docs/Docs/PROJECT_STATUS.md`.
- `Docs/Docs/AUDIO_VFX.md §§1,3`, `Docs/Docs/TESTING.md`; `Assets/UnityTemplates/Modules/Core/Audio/Runtime/AudioCue.cs`, `AudioService.cs`, `AudioContracts.cs`.

## Результат

`PASS` по трём acceptance checks Task 087: отмена останавливает action loop, восстановление активного цикла не повторяет one-shot/jingle, Master mute и отдельные audio sliders работают через `AudioMixer`. Аудиофайлы и плейлист не импортированы: это owner-gated объём Task 088.

## Реализация

- Использован существующий `RD.Audio` (`AudioService`, `AudioCue`, `AudioVoiceHandle`); новые пакеты и копии template source не добавлялись.
- `GameAudio.mixer` содержит `Master`, `Music`, `Ambience`, `SFX/World`, `SFX/Foley`, `UI` и exposed-параметры громкости. Три runtime scope получают одну ссылку на Mixer.
- `AudioCueCatalog` валидирует стабильные ключи, routing, 2D UI/music и пространственные world cues; `AudioLoopRegistry` владеет циклическими voices, pause/resume, fade и cleanup.
- `MusicController` выбирает плейлист по состояниям Main Menu, daypart и Build Mode; переходы используют cue fade-in/out, а завершение трека продвигает playlist на следующем tick.
- `AudioActionSignalBridge` слушает execution signals, ограничивает частоту one-shot cues с учётом скорости ×1/×3/×10, останавливает action loops и при восстановлении сессии поднимает только активные looping cues.
- `AmbienceZone` запускает/останавливает локальный loop по trigger enter/exit управляемого персонажа; mute, Music, Ambience, SFX и UI настройки независимо сохраняются через `GameSettings`.
- Ключ `settings.ui_volume` уже присутствовал в текущих Unity String Tables на всех 13 локалях; таблицы и переводы этим заданием не изменялись.

## Изменённые области

- Runtime: `Assets/_Project/Runtime/Presentation/Audio/`, `GameSettings.cs`, `SettingsScreenView.cs`, `MainMenuScope.cs`, `InteractionPrototypeScope.cs`, `WillowbrookScope.cs` и соответствующие asmdef references.
- UI/tests: `Assets/_Project/UI/Screens/Settings/Settings.uxml`; audio EditMode/PlayMode checks, `InteractionPrototypePlayTests.cs` и `SettingsPlayTests.cs`.
- Unity assets: `Assets/_Project/Settings/Audio/GameAudio.mixer` и его `.meta` содержат проверенную иерархию/exposed-параметры. Текущие версии `MainMenu`, `InteractionPrototype`, `Willowbrook` уже имеют ссылку на Mixer; сцены этим выполнением не сохранялись.
- Документация: `Docs/Tasks.md`, `PROJECT_STATUS.md`, `IMPLEMENTATION_STATUS.md`, `TESTING.md`, `DOCUMENT_INDEX.md` и этот отчёт.

## Проверки

- `PASS` — `unity recompile`: `up_to_date`, 0 ошибок; Editor `7000.0.0b1`, Edit Mode.
- `PASS` — `AudioPresentationTests`: 20/20; daypart boundaries, decibel mapping, Mixer groups/parameters, action cooldown scaling, empty/invalid catalog.
- `PASS` — целевой PlayMode audio набор: `AudioPresentationPlayTests` 2/2, три audio lifecycle checks в `InteractionPrototypePlayTests` 3/3, `SettingsPlayTests.AudioSlidersSetIndependentMixerGroupsAndMasterCanMute` 1/1.
- `FAIL` — полный EditMode: 681/684. `SharedModularWorldKitTests` сообщает отсутствующий measured value, Sushi-derived `floor_wood` в manifest и отказ перезаписать `fence_panel_2_4m.prefab` с неизвестным source. Эти staged WorldKit files не менялись.
- `PASS` — полный PlayMode: 123/123, 0 failed/skipped/inconclusive.
- Console после полного PlayMode: `console get` после cursor 1766 вернул 0 новых errors; три более ранние записи 1761/1762/1765 относятся к negative-path LeaveToMenu и существующему NavMesh diagnostic, не к audio-specific tests. Editor оставлен в Edit Mode, сцена clean.
- `NOT RUN` — ручное прослушивание и standalone build; проект пока не содержит выбранных аудиоклипов, поэтому проверить качество звука невозможно.

## Решения и остаток

- `Core/Audio/README.md` отсутствует в linked module; перед интеграцией прочитаны реальные `AudioCue.cs`, `AudioService.cs`, `AudioContracts.cs` в `Assets/UnityTemplates/Modules/Core/Audio/Runtime`. Template files не редактировались.
- Рабочая копия содержит staged additions/modifications в audio code, Mixer и scene files, а также staged/unstaged расхождения в тестах и docs. `git add`, commit и destructive git commands не выполнялись; другие staged scene changes (camera/light/HUD fields) сохранены и не приписываются Task 087.
- `Task 088` остаётся у владельца: выбор музыки и sound packs. До его решения не добавлять клипы, не создавать production cue catalog entries и не заявлять прослушивание PASS.
- Следующим незаблокированным task на момент отчёта был `089 VFX`; он закрыт отдельно в `Task089_Report.md`. После него остаются owner-gated Task 088 и tasks с незакрытыми зависимостями.