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
| Kenney: ui-pack, cursor-pack, game-icons, input-prompts 1.5, particle-pack, impact/interface/ui sounds, music-jingles, rpg-audio, furniture-kit | CC0 | `License.txt` / `license.txt` в каждой папке |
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

### Музыка в `Audio/Music/Music` (09.12.2026)

В папке `Audio/Music/Music` лежали 7 отдельных треков без локального файла лицензии. Источники найдены по метаданным файлов и страницам авторов; для всех добавлен общий `License.txt`.

| Трек | Автор | Лицензия | Источник |
|---|---|---|---|
| `003_Vaporware.mp3` | The Cynic Project (Alex Smith) | CC0 1.0 | https://opengameart.org/content/calm-piano-1-vaporware |
| `cozy_puzzle_in-game_2_bpm90.ogg` | MintoDog | CC0 1.0 | https://opengameart.org/content/cozy-puzzle-in-game-2 |
| `first_light_particles.wav` | Yoiyami | CC0 1.0 | https://opengameart.org/content/first-light-particles-%E2%80%93-cc0-atmospheric-pianoambient-track |
| `forget_me_not_in_f_major_looped.ogg` | Kistol | CC0 1.0 | https://opengameart.org/content/forget-me-not |
| `Relaxing%20Piano%20Music.mp3` | Kevin MacLeod | CC BY 4.0 | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1500075 |
| `Tranquility%20Base.mp3` | Kevin MacLeod | CC BY 4.0 | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100614 |
| `Wholesome.mp3` | Kevin MacLeod | CC BY 4.0 | https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1900022 |

Для трёх треков Incompetech в `License.txt` записан обязательный текст атрибуции; при выпуске он должен попасть в credits. CC0-треки атрибуции не требуют. Аудиофайлы не изменялись, имена сохранены как при скачивании (включая `%20`).

Итог: `ASSET_REGISTER.csv` — 39 строк; у 31 есть локальный файл лицензии (29 ровно `LICENSE_FILE_PRESENT` + 2 строки UAL/UAL2 с дополнением Task 017), включая Noto Sans CJK и Kenney Furniture Kit 2.0; 8 ожидающих — не импортированные паки. Пропусков среди импортированных материалов нет.

## Проверка

- PASS: все пять добавленных файлов импортированы Unity как `TextAsset`; `.meta` созданы редактором.
- PASS: дубликатов GUID в проекте нет (16 619 мета-файлов, 0 дубликатов на 09.12.2026, включая параллельные изменения владельца).
- PASS: `unity command console status` после `AssetDatabase.Refresh()` — `compilationFailed: false`, 0 ошибок консоли.
- PASS: `ASSET_REGISTER.csv` разбирается как CSV: 39 строк, у 31 есть локальный файл лицензии (29 ровно `LICENSE_FILE_PRESENT` + 2 с дополнением Task 017), 8 ожидающих — не импортированные паки.
- NOT RUN: EditMode/PlayMode — правки касаются только текстовых файлов лицензий, документации и CSV; код не менялся.

## Документы обновлены

- `Docs/Docs/AssetAudit_001.md` — таблица паков, раздел «Лицензии сторонних паков: подтверждены и записаны» и новый раздел «Полная проверка лицензий».
- `Docs/Docs/ASSET_REGISTER.csv` — 39 строк, у 31 есть локальный файл лицензии (29 ровно `LICENSE_FILE_PRESENT` + 2 строки UAL/UAL2 с дополнением Task 017), включая все импортированные паки Quaternius и Kenney, JMO/Cartoon FX, Kino Bloom, Sonniss, Abstraction и 7 музыкальных треков.
- `Docs/Docs/PROJECT_STATUS.md` — строка о лицензиях, блокер о неподтверждённых лицензиях снят.
- `Docs/TASK_LIST.md` — пункт владельца переформулирован: подтверждение лицензий выполнено, осталось сохранить подтверждение получения Asset Store-ассетов к Task 095.
- `Docs/Docs/SUPPORT_ASSETS.md` — три трека Incompetech отмечены как импортированные, добавлено примечание о 7 треках в `Audio/Music/Music`.
- `Assets/ThirdPartyAssets/Effects/UnityTechnologies/ParticlePack/License.txt` — добавлена ссылка на Unity Companion License для TextMesh Pro.
- `Assets/ThirdPartyAssets/Audio/Music/Music/License.txt` — общая лицензия на 7 треков (4 CC0 + 3 CC BY 4.0) с текстом атрибуции.

## Следующий шаг

Отдельных задач из этой работы нет. К релизу сохранить подтверждения получения Asset Store-ассетов из аккаунта.
