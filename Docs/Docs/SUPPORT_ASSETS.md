# Supporting free assets — UI, audio, VFX and tools

0.2 · дополнение к ART_ASSETS.md и ASSET_REGISTER.csv. Не менять основной 3D-стиль Quaternius. Ни один дополнительный пакет не скачан/импортирован в рамках подготовки документа. Ссылки — страницы источников, не обещание доступности любого файла. Для кандидатов проверить лицензию конкретной версии при скачивании. Бесплатная цена ≠ право коммерческого распространения.

| Приоритет | Источник | Применение | Лицензия / действие |
|---|---|---|---|
| P0 UI | [Phosphor Icons](https://phosphoricons.com/) / [repository](https://github.com/phosphor-icons/core) | Иконки Regular и Fill | MIT-кандидат; сохранить LICENSE точного релиза |
| P0 UI | [Nunito Sans](https://fonts.google.com/specimen/Nunito+Sans) | UI с кириллицей | OFL-кандидат; проверить набор glyphs и лицензию скачанной версии |
| P0 UI | [Kenney UI Pack](https://kenney.nl/assets/ui-pack) | Прототип кнопок, панелей, sliders | CC0-кандидат; проверка страницы и архива |
| P1 UI | [Kenney Cursor Pack](https://kenney.nl/assets/cursor-pack) | Курсоры | CC0-кандидат |
| P1 UI | [Kenney Input Prompts](https://kenney.nl/assets/input-prompts) | Подсказки клавиш | CC0-кандидат |
| P0 audio | [Kenney UI Audio](https://kenney.nl/assets/ui-audio) | `click1.ogg` уже подключён как `ui.click` | CC0; локальный `License.txt` и страница проверены 27.12.2026 |
| P0 audio | [Kenney Interface Sounds](https://kenney.nl/assets/interface-sounds) | Расширение набора UI | CC0-кандидат; выбрать один согласованный набор |
| P1 audio | [Kenney Impact Sounds](https://kenney.nl/assets/impact-sounds) | Мягкие удары/foley | CC0 по странице источника (07.12.2026) |
| P1 audio | [Sonniss GDC 2026](https://gdc.sonniss.com/) | Перелистывание страниц для `read`; городской courtyard ambience Willowbrook | Выбранные WAV разрешены royalty-free для коммерческих проектов; локальный PDF/Readme и страница проверены 27.12.2026. Не продавать исходники, не использовать для AI training; остальная библиотека не аудирована |
| P1 audio | [Freesound](https://freesound.org/) | Заполнение пробелов: бытовая техника, птицы, дождь, дверь | Проверять каждый файл, предпочтительно CC0; CC BY требует атрибуции; NC исключить |
| P1 music | [Incompetech](https://www.incompetech.com/music/royalty-free/music.html) | Основной кандидат для спокойного инструментального OST | У конкретных треков CC BY 4.0; сверить карточку; [FAQ](https://web.incompetech.com/music/royalty-free/faq.html) |
| P1 music | [Wholesome — Kevin MacLeod](https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1900022) | Кандидат на дневную музыку | CC BY 4.0 по карточке; импортирован в `Audio/Music/Music`, лицензия и атрибуция в `License.txt` |
| P1 music | [Relaxing Piano Music — Kevin MacLeod](https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1500075) | Кандидат на спокойный фон | CC BY 4.0 по карточке; импортирован в `Audio/Music/Music`, лицензия и атрибуция в `License.txt` |
| P2 music | [Tranquility Base — Kevin MacLeod](https://www.incompetech.com/music/royalty-free/index.html?isrc=USUAN1100614) | Кандидат для ночи/паузы | CC BY 4.0 по карточке; импортирован в `Audio/Music/Music`, лицензия и атрибуция в `License.txt` |
| P2 music | [OpenGameArt](https://opengameart.org/) | Резерв музыкальных лупов и звуков | Лицензия по конкретному файлу; 4 импортированных трека — CC0 |
| P0 VFX | Unity Particle System + URP | Пар, вода, пыль, подсветка | Встроенные средства; собственные простые материалы |
| P1 animation | [Mixamo](https://www.mixamo.com/) | Резерв локомоции и жестов, если Quaternius не закрывает потребность | Проверить текущие условия Adobe и rig; не распространять raw library; не делать обязательной зависимостью |
| P1 tools | [Audacity](https://www.audacityteam.org/) | Обрезка, петли, уровни | Внешний бесплатный редактор; лицензии аудиофайлов не меняются |
| P1 tools | [Inkscape](https://inkscape.org/) | Экспорт SVG/PNG при необходимости | Внешний редактор; не требуется runtime dependency |

Подтверждение внешних источников в этом дополнении ограничено страницами Kenney Impact, Sonniss 2026, Incompetech и карточками треков; другие позиции — кандидаты, включая ранее предложенные UI-наборы. Не выдавать их за прошедший импорт или юридический аудит.

AUD-13 использует только существующие файлы: Kenney `click1.ogg` и два Sonniss WAV (перелистывание страниц и городской двор). Их точные пути, использование и локальные license files записаны в `ASSET_REGISTER.csv`; bundle-wide review и ручное прослушивание не выполнены.

Проверка 09.12.2026: в `Assets/ThirdPartyAssets/Audio/Music/Music` импортированы 7 треков — Wholesome, Relaxing Piano Music, Tranquility Base (Kevin MacLeod, CC BY 4.0) и Vaporware, Cozy Puzzle In-Game 2, First Light Particles, Forget Me Not (OpenGameArt, CC0). Источники, лицензии и обязательный текст атрибуции записаны в `License.txt` рядом с треками.

## Технические пакеты Unity (не импортировать автоматически)

AI Navigation, Cinemachine, Animation Rigging, Input System, Localization, Test Framework и ProBuilder могут быть полезны, если совместимы с установленной версией Unity и уже присутствуют/одобрены. UI Toolkit, AudioMixer, Animator, Particle System, Profiler — использовать штатные возможности. Пакет не заменяет проверку пригодности и лицензии. Не добавлять DOTS, VFX Graph, стороннюю экономику или готовый AI-фреймворк ради списка возможностей.

## Правила отбора

1. Сначала сделать комнату и UI-прототип; затем подобрать только нужные звуки для уже работающих действий. Не загружать гигабайтные аудиобиблиотеки в Unity целиком.
2. Для музыки прослушать кандидатов, выбрать единый стиль и записать лицензии/точные titles/URLs. Атрибуция Incompetech — по актуальному FAQ и карточке трека, с указанием автора, источника, лицензии и изменений.
3. SVG может потребовать отдельного пакета или импорта; если его нет, экспортировать нужные иконки в PNG 1×/2×, проверить цвет, прозрачность и масштаб. Не вводить пакет автоматически.
4. Не заимствовать UI, логотипы, шрифты, музыку и бренды из The Sims/Steam/YouTube. Внутриигровые платформы вымышленные. Исключать NC, неизвестные права, неразрешённое распространение исходников. Для CC BY, MIT, OFL выполнить условия notice и attribution; при спорных условиях — не использовать до выяснения.
5. Регистрировать каждый реально используемый файл/пакет: asset ID, источник, версия, дата, license, автор, credit text, local license file, изменения, проверка commercial use, status. Сырые restricted архивы не выкладывать в публичный Git. Лицензии хранить вместе с разрешёнными проектными файлами; релизные credits формировать из реестра.
