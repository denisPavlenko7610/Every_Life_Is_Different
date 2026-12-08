# Лицензии сторонних ассетов (вне плана)

Дата: 08.12.2026. Запрос владельца: найти в интернете лицензии для паков, у которых не было локального файла лицензии, и добавить их в проект.

## Что проверено и добавлено

| Пак | Автор / издатель | Лицензия | Источник | Файл в проекте |
|---|---|---|---|---|
| Sushi Restaurant Kit | Quaternius | CC0 1.0 (страница пака: 108 моделей, май 2023) | https://quaternius.com/packs/sushirestaurantkit.html | `Assets/ThirdPartyAssets/Packs/Sushi Restaurant Kit - May 2023/License.txt` |
| Human Basic Motions 2.4 FREE | Kevin Iglesias | Standard Unity Asset Store EULA / Fab Standard License | раздел License в `Human Basic Motions 2.4 FREE.pdf`; https://www.keviniglesias.com/#license | `Assets/ThirdPartyAssets/Animations/Human Animations/License.txt` |
| URP Dynamic Weather System 1.1.0 | CCreaTuMundo, Asset Store id 370650 | Standard Unity Asset Store EULA, free | https://assetstore.unity.com/packages/tools/particles-effects/urp-dynamic-weather-system-370650 | `Assets/ThirdPartyAssets/DynamicWeatherSystem/License.txt` |
| Particle Pack 3.3 | Unity Technologies, Asset Store id 127325 | Standard Unity Asset Store EULA, free | https://assetstore.unity.com/packages/vfx/particles/particle-pack-127325 | `Assets/ThirdPartyAssets/Effects/UnityTechnologies/ParticlePack/License.txt` |

Phosphor Icons не требовал новых файлов: `Assets/ThirdPartyAssets/UI/phosphor-icons/LICENSE` уже содержал MIT (2020–2024 Phosphor Icons). Cartoon FX Remaster FREE содержит условия лицензии в `Readme Cartoon FX Remaster FREE.html` (Standard Unity Asset Store EULA, Appendix 1).

Полный текст EULA: https://unity.com/legal/as-terms.

## Оговорки

- Sushi Restaurant Kit: страница пака указывает CC0; общая лицензия Quaternius (QAL v1.0 от 28.08.2026) распространяется на более поздние релизы и по её тексту не имеет обратной силы. Оба варианта разрешают коммерческое использование без указания автора и запрещают перепродажу самих ассетов.
- Для Asset Store-ассетов файл фиксирует лицензию и страницу, но не заменяет подтверждение получения из аккаунта. К релизу (Task 095) сохранить историю загрузок или бесплатного получения.

## Повторная проверка: все импортированные ассеты (08.12.2026)

Запрос владельца: проверить, у всего ли есть лицензии. Проверены все группы сторонних материалов в проекте, включая те, где файл уже был.

| Группа | Лицензия | Локальный файл |
|---|---|---|
| Quaternius: Ultimate House Interior, Ultimate Modular Men/Women, Downtown City MegaKit, Stylized Nature MegaKit, Universal Animation Library 1/2, Ultimate Food Pack | CC0 1.0 | `License.txt` / `License_Standard.txt` в каждой папке |
| Sushi Restaurant Kit (Quaternius) | CC0 1.0 по странице пака | `Packs/Sushi Restaurant Kit - May 2023/License.txt` |
| Kenney: ui-pack, cursor-pack, game-icons, input-prompts 1.5, particle-pack, impact/interface/ui sounds, music-jingles, rpg-audio | CC0 | `License.txt` / `license.txt` в каждой папке |
| Human Basic Motions 2.4 FREE (Kevin Iglesias) | Asset Store EULA / Fab Standard License | `License.txt` + PDF-руководство |
| Cartoon FX Remaster Free (JMO Assets) | Standard Unity Asset Store EULA | `Readme Cartoon FX Remaster FREE.html` |
| Kino Bloom (Keijiro Takahashi) | MIT | `Kino Bloom License.txt` |
| Particle Pack (Unity Technologies) | Standard Unity Asset Store EULA | `License.txt` |
| TextMesh Pro внутри Particle Pack | Unity Companion License v1.4 | ссылка добавлена в `ParticlePack/License.txt`; LiberationSans — `LiberationSans - OFL.txt` |
| URP Dynamic Weather System (CCreaTuMundo) | Standard Unity Asset Store EULA | `License.txt` |
| Sonniss GDC 2026 Game Audio Bundle | royalty-free | `License - GDC Game Audio.pdf` + `Readme.txt` |
| Abstraction Music Loop Bundles (11 папок) | CC0 | `_LICENSE.txt` в каждой папке |
| Phosphor Icons | MIT | `LICENSE` |
| Шрифты проекта: Noto Sans, Nunito, Nunito Sans | SIL Open Font License | `OFL.txt` и `README.txt` в папках шрифтов |

Лицензии паков Kenney покрывают и шрифты внутри этих паков; иконочные шрифты Phosphor покрыты MIT. Пакеты Unity из `Packages/manifest.json` лицензируются Package Manager и в `Assets` копий не имеют. `Assets/UnityTemplates` — связанный исходный код соседнего репозитория шаблонов, вне рамок этого проекта.

Не импортированы в проект (локального файла нет и не требуется): Ultimate Furniture Pack, Furniture Pack, Modular Streets, Buildings Pack, Ultimate Buildings Pack, Ultimate Stylized Nature, Cars Pack, Universal Base Characters — в `ASSET_REGISTER.csv` они остаются на уровне проверенной страницы.

Итог: `ASSET_REGISTER.csv` — 35 строк, 27 `LICENSE_FILE_PRESENT`. Пропусков среди импортированных материалов нет.

## Проверка

- PASS: все четыре файла импортированы Unity как `TextAsset`; `.meta` созданы редактором.
- PASS: дубликатов GUID в проекте нет (16 407 мета-файлов, 0 дубликатов).
- PASS: `unity command console status` после `AssetDatabase.Refresh()` — `compilationFailed: false`, 0 ошибок консоли.
- PASS: `ASSET_REGISTER.csv` разбирается как CSV: 35 строк, 27 со статусом `LICENSE_FILE_PRESENT`, 8 ожидающих — не импортированные паки.
- NOT RUN: EditMode/PlayMode — правки касаются только текстовых файлов лицензий, документации и CSV; код не менялся.

## Документы обновлены

- `Docs/Docs/AssetAudit_001.md` — таблица паков, раздел «Лицензии сторонних паков: подтверждены и записаны» и новый раздел «Полная проверка лицензий».
- `Docs/Docs/ASSET_REGISTER.csv` — 27 строк со статусом `LICENSE_FILE_PRESENT`, включая все импортированные паки Quaternius и Kenney, JMO/Cartoon FX, Kino Bloom, Sonniss и Abstraction.
- `Docs/Docs/PROJECT_STATUS.md` — строка о лицензиях, блокер о неподтверждённых лицензиях снят.
- `Docs/TASK_LIST.md` — пункт владельца переформулирован: подтверждение лицензий выполнено, осталось сохранить подтверждение получения Asset Store-ассетов к Task 095.
- `Assets/ThirdPartyAssets/Effects/UnityTechnologies/ParticlePack/License.txt` — добавлена ссылка на Unity Companion License для TextMesh Pro.

## Следующий шаг

Отдельных задач из этой работы нет. К релизу сохранить подтверждения получения Asset Store-ассетов из аккаунта.
