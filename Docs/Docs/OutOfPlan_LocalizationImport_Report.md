# Отчёт вне плана — импорт Unity Localization из GameData

Дата: 07.12.2026.

> Обновление 08.12.2026 (Task 014): блокеры сняты. Гейт `owner_reviewed_final` убран, тексты читаются из `GameData/Texts/`, недостающие ключи добавлены; реальный dry-run: `343 keys across 13 locales; ready`. Применение импорта — этап B Task 014.

## Результат

- PASS — Unity Localization `2.0.0` и Addressables `5.0.0` разрешены установленной Unity `7000.0.0a23`; Unity не обновлялась.
- PASS — добавлен проверяемый Editor-импортёр с dry-run, явным подтверждением, валидацией 13 локалей и защитой таблицы от ручных изменений.
- BLOCKED — импорт таблицы по реальному GameData намеренно остановлен: шесть используемых имён Actions/Items имеют статус `draft_ai_review_required`, а 11 обязательных runtime-ключей отсутствуют в одобренных источниках.
- NOT RUN — создание Unity String Table и runtime-миграция на `RD.Localization`; legacy `UiStrings.asset` и сцена сохранены без изменений.

## Решения

- В первом шаге плана разрешено добавить пакетные зависимости, чтобы сохранить исходную цель генерации Unity String Table. Использованы версии, уже разрешаемые sibling-проектом Unity 7: Localization `2.0.0`, Addressables `5.0.0`.
- Для этой миграции принимается только корпус `UIStrings.csv`. Имена из `Actions.csv`/`Items.csv` импортируются лишь при точном `localization_status=owner_reviewed_final`; подтверждение статуса оставлено владельцу.
- Не добавлять придуманные переводы, aliases или fallback. Legacy provider и ссылки на `UiStrings.asset` сохраняются до полного покрытия runtime-ключей.

## Изменения

- Добавлены `GameDataLocalizationImporter`, модель import plan и Editor-only fingerprint state. Импортёр читает только `UIStrings.csv`, используемые строки `Actions.csv`/`Items.csv` и ключи из `InteractionPrototype.unity`.
- Добавлены проверки повторных/пустых ключей, 13 locale columns и значений, placeholder syntax/consistency, review status, runtime coverage и изменений уже созданной таблицы.
- Добавлены EditMode-тесты для валидного набора, ошибок CSV/placeholders/coverage, review gate, детерминированности fingerprint, dry-run без изменений и отказа применять невалидный план.
- Существующий `UiStrings.asset` и ссылки на него не менялись. В `RD.Localization`, composition root и HUD изменений пока нет.

## Файлы

- `Packages/manifest.json`, `Packages/packages-lock.json`
- `Assets/_Project/Editor/LifeSim.Editor.asmdef`
- `Assets/_Project/Editor/Content/Localization/GameDataLocalizationImporter.cs`
- `Assets/_Project/Editor/Content/Localization/GameDataLocalizationImportPlan.cs`
- `Assets/_Project/Editor/Content/Localization/GameDataLocalizationImportState.cs`
- `Assets/_Project/Tests/EditMode/GameDataLocalizationImporterTests.cs`
- `.junie/plans/reuse-gamedata-localization.md`
- `Docs/Docs/PROJECT_STATUS.md`

## Проверки

- PASS — focused EditMode: 9/9.
- PASS — полный EditMode: 123/123.
- PASS — полный PlayMode: 10/10.
- PASS — реальный project dry-run прочитал 333 строки UI-каталога и сообщил все шесть неутверждённых контентных имён и все 11 отсутствующих runtime-ключей; AssetDatabase paths не изменились.
- PASS — после возврата Editor команда `unity status` подтвердила Unity `7000.0.0a23` в состоянии `ready`; итоговый Unity `Editor.log` не содержит ошибок компиляции.
- NOT RUN — live Editor Console snapshot; проверен `Editor.log`, но console command не запускался.
- NOT RUN — успешное создание/повторный импорт таблицы: текущий dry-run правильно блокирует применение по решению владельца и пробелам в ключах.

## Блокеры и ручные шаги

- После отдельной проверки имён действий `sit`, `sleep`, `take_food` и предметов `bed_basic`, `fridge_basic`, `sofa_basic` владелец может обновить их `localization_status` на `owner_reviewed_final`; не менять исходные переводы в рамках этого импорта.
- Добавить полные значения для ключей `status.approach`, `hud.cancel`, `msg.slot_occupied`, `msg.approach_timeout`, `msg.unreachable` и ключей имён выше на все 13 локалей либо явно зафиксировать проверенные source mappings.
- После устранения gates запустить меню `LifeSim/Content/Localization/Dry Run`, сверить отчёт, затем подтвердить `LifeSim/Content/Localization/Import...`. Не переключать UI и не удалять legacy provider/asset до успешной PlayMode-проверки.

## Следующий шаг

- Завершить source data/approval gates, повторно выполнить dry-run и только после его `ready` продолжить шаг 2 плана с подключением `RD.Localization`.