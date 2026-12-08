# Task 014 — локализация v1

Дата: 08.12.2026. Статус: ВЫПОЛНЕНО (этапы A и B). Блок 014 удалён из `TASK_LIST.md`.

## Что сделано

1. **Разделение GameData** (решение владельца). Все тексты вынесены из 27 каталогов в `Docs/Docs/GameData/Texts/<Каталог>.csv` (`key,en,ru,uk,zh_cn,es,pt_br,de,fr,ja,pl,ko,tr,zh_tw`, 7003 строки + 337 UIStrings). Ключ `<префикс>.<id>.<поле>`; каталоги данных потеряли текстовые колонки и `localization_status`. `UIStrings.csv` перенесён в `Texts/`, его статусные колонки `integration_status` и `localization_status` удалены. Миграция выполнена одноразовым скриптом (удалён после проверки; перепроверено: уникальность ключей, ни одной пустой ячейки, повторный запуск ничего не меняет).
2. **Валидатор** (`LifeSim.Editor`): `TextSchema`, загрузка `Texts/`, новые правила `GD040–GD046` (нет файла, нет колонки, нет ключа у строки, пустой перевод, ключ без строки, повтор ключа, неизвестный файл); `GD030–GD033` (placeholders, `arguments`) работают на всех 13 локалях. Реальный прогон: 0 ошибок, 0 предупреждений, 1 info (`DialogueTemplates.csv:19`, объявленный, но не использованный аргумент `employer`; данные не менял).
3. **Определения**: `Item/Food/Recipe/ActionDefinition` больше не содержат `NameEn/NameRu`, у них `NameKey` (`ContentTextKeys`). Загрузчик и тесты обновлены.
4. **Импортёр Unity Localization**: читает `Texts/`, убран гейт `owner_reviewed_final` (владелец принял корпус 2026-12-07). Реальный dry-run: `343 keys across 13 locales; ready` (было 17 блокеров). Импорт применён: String Table `LifeSimStrings` (13 локалей) в `Assets/_Project/Content/Localization/`.
5. **Новые строки** (по 13 локалей): `status.approach` (`{action}`), `msg.slot_occupied`, `msg.approach_timeout`, `msg.unreachable`. Для отмены использован существующий `common.cancel` (HUD и импортёр переключены с `hud.cancel`).
6. **Ядро текста** (`LifeSim.Application/Text`, без UnityEngine, 6 файлов по просьбе владельца упростить): `LocaleCodes`, `PluralRules` (CLDR для 13 локалей), `TextArguments` (типизированные: текст, целое, деньги в minor units, процент, игровое время), `MessageFormatter` (именованные `{name}`, форматы чисел/денег/процентов/времени по локали; `LocaleFormat` вложен), `TemplateCatalog`, `TextService` (смена языка, событие, режимы `Development`/`Release`, журнал пропущенных ключей, псевдолокализация +35 % через `TextService.ToPseudo`).
7. Множественные числа: варианты ключа `<key>.one/.few/.many/.other`; `.other` обязателен, формат остаётся `{name}` и совместим с валидатором.
8. Правка `AGENTS.md`: путь `GameData/Texts/UIStrings.csv`. Обновлены `GameData/README.md`, `TEXT_RULES.md`, `CATALOG_INDEX.md`.

## Этап B: runtime

- `LifeSim.Infrastructure/Localization/UnityStringTableReader.Read(tableName)` читает сырые шаблоны всех локалей из Unity String Table в `TemplateCatalog` (код локали `pt-BR` -> `pt_br`). Это единственный класс над Unity Localization; форматирование, множественные числа, fallback и режимы остаются в `TextService`. Smart Strings не используются.
- `InteractionPrototypeScope` регистрирует `TextService` (режим `Development` в Editor и debug-сборке, иначе `Release`; язык из `SystemLanguage`, неизвестный -> `en`; пропуски пишутся `Debug.LogWarning`). Выбор языка в настройках и его сохранение — задача настроек, не 014.
- `InteractionHudView` форматирует `status.approach` с именованным аргументом `{action}`; ключи действий и предметов строятся `ContentTextKeys`.
- Удалены `ITextProvider`, `TextKeys`, `LocalizedTextProvider`, `StringTable`, `UiStrings.asset`; из сцены `InteractionPrototype` убрана осиротевшая ссылка `_strings` (пересохранение через Editor API, одна строка diff).
- Заодно: в `MainMenuBootstrap.cs` (новый файл владельца, не из этой задачи) `Application.Quit()` заменён на `UnityEngine.Application.Quit()`: внутри `LifeSim.Presentation.MainMenu` имя `Application` резолвилось в namespace `LifeSim.Application` и ломало компиляцию.

## Оценка `Framework/Localization` (`RD.Localization`)

Слинкован (Editor был закрыт), компилируется с 0 ошибок в Unity 7. **Отвергнут как runtime-основа**: держит одну текущую локаль, ориентирован на Smart Strings, не даёт fallback на EN только в dev с журналом, не даёт псевдолокализацию и режим «release = пустая строка», не знает именованных типизированных аргументов и CLDR-множественных вариантов по отдельным ключам. Взяты стандартные Unity Localization (String Table + импортёр), поверх них свой `TextService`. Запись `Modules/Framework/Localization` в `UnityTemplates.txt` сейчас ничем не используется; снять линк можно при закрытом Editor.

## Проверки

- PASS — `unity recompile`, Console: 0 ошибок.
- PASS — EditMode 282/282 (новые: 67 в `LocalizationTests`, 12 текстовых в `GameDataValidatorTests`; импортёр и определения переписаны под `Texts`).
- PASS — PlayMode 12/12 (после перевода HUD и scope на `TextService`).
- PASS — реальный валидатор GameData и реальный dry-run импорта (см. выше).
- PASS — импорт String Table и перевод HUD/scope на `TextService`: компиляция чистая, EditMode 282/282.
- NOT RUN — ручная проверка смены языка в Play: переключателя языка в UI пока нет (Task 015/настройки).

## Решения для подтверждения

- Символ игровой валюты — `$` (`LocaleFormat.GameCurrencySymbol`); место символа и разделители по локали. Дробь в деньгах скрывается, если центов нет.
- Время: 12-часовое только для `en`, остальные 24-часовые; дата — номер дня (`hud.day`); названия дней недели и фаз суток в корпусе отсутствуют — добавить новыми ключами в Task 015 вместе с HUD.
- `release`: пропавшая строка даёт пустую строку (ключ не показывается, другая локаль не подставляется); `development`: EN-fallback только из `en` и запись в журнал.
- Минимальная группировка тысяч: `es`, `pl` группируют с 5 цифр (CLDR).
- RNG в проекте пока нет: независимость смены языка от симуляции обеспечена слоями (Application не знает состояний) и проверена тестом на чистоту форматирования и неизменность времени/денег.
