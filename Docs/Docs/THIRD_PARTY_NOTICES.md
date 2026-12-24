# Third-party notices — рабочий реестр

v0.3 · этот документ не является финальными credits. Ниже — рабочий реестр семейств; фактические импорты и их локальные лицензии фиксируются в ASSET_REGISTER.csv. Не копировать неподтверждённые лицензии в публичный build.

| Семейство | Источник | Что проверить | Статус |
|---|---|---|---|
| Quaternius | https://quaternius.com/ | Лицензию каждого архива (CC0/QAL), free tier, ограничения redistribution | CANDIDATE |
| Microsoft Rocketbox | https://github.com/microsoft/Microsoft-Rocketbox | MIT: при выпуске включить в credits текст лицензии и строку авторских прав | VERIFIED: 115 персонажей и 4 анимации, тексты в `Characters/Microsoft Rocketbox/LICENSE.md` и `Animations/Microsoft Rocketbox/LICENSE.md` |
| Kenney | https://kenney.nl/assets | Лицензию конкретного набора и оригинальный текст | CANDIDATE |
| Phosphor | https://phosphoricons.com/ | MIT notices для реально используемого пакета | CANDIDATE |
| Nunito / Nunito Sans | https://fonts.google.com/ | OFL, family/version и notice | CANDIDATE |
| Mixamo | https://www.mixamo.com/ | Условия конкретных загрузок и запрет отдельной перепродажи | CANDIDATE |
| Sonniss | https://gdc.sonniss.com/ | Лицензию конкретного года, ограничения распространения исходников | CANDIDATE |
| Abstraction | https://tallbeard.itch.io/music-loop-bundle | Лицензию выбранных треков | CANDIDATE |
| Incompetech | https://incompetech.com/ | Атрибуцию выбранной композиции и версию CC | VERIFIED: 3 трека (Wholesome, Relaxing Piano Music, Tranquility Base), CC BY 4.0, текст атрибуции в `Assets/ThirdPartyAssets/Audio/Music/Music/License.txt`; при выпуске включить в credits |
| OpenGameArt | https://opengameart.org/ | Лицензию конкретного файла | VERIFIED: 4 трека (Vaporware, Cozy Puzzle In-Game 2, First Light Particles, Forget Me Not), CC0 1.0, источники в `Audio/Music/Music/License.txt` |
| Asset Store packages | https://assetstore.unity.com/ | EULA, restricted assets, условия seat/redistribution | CANDIDATE |

## Запись для каждого реально используемого источника
AssetId/pack/version, author, source URL, date acquired, local license path, license name/version, attribution text, modifications, used files/build scope, rights status, reviewer. Сохранять оригинальный текст лицензии и подтверждение источника отдельно от игровых префабов. Не распространять исходные сторонние наборы вместе с игрой как библиотеку. Для MIT/OFL и подобных лицензий включать требуемые notices, для CC BY — автор, источник, лицензия и изменения, если применимо. Не считать бесплатность разрешением на любое использование.

## AI content
Раздельно отмечать инструменты для кода и контент, видимый игроку: тексты, музыка, изображения, модели, локализация. Для каждого shipped элемента фиксировать происхождение, проверку и правки. Не объявлять контент AI-free без аудита. Проверить требования Steam Content Survey перед публикацией. Не вставлять личные данные или чужие закрытые материалы в генератор.

## Gate
UNKNOWN/MISSING/RESTRICTED — не включать в публичный build до решения. CANDIDATE — не значит CLEARED. Финальный THIRD_PARTY_NOTICES формируется из фактического состава сборки; лицензии и атрибуция проверяются по первоисточникам. Ответственный — владелец проекта.
