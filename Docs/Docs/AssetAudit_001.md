# AssetAudit_001 — аудит импортированных ассетов (Task 001)

Дата: 07.12.2026. Все цифры сняты из открытого Editor (`AssetDatabase`, импортёры моделей) и с диска; ничего не взято из GDD или по памяти. Статус «не проверено» означает, что подтверждающего файла в импортированной папке нет.

Цифры разделов 2–4 сняты до очистки импорта от 07.12.2026; что было удалено после этого, описано в разделе 8.

## 1. Окружение (AC01)

| Параметр | Значение |
|---|---|
| Unity | `7000.0.0a23 (44b2333ec962)`. Задача началась на `6000.7.0b11`; владелец перевёл проект на Unity 7 по ходу работы (см. DECISIONS D18) |
| Render pipeline | URP `com.unity.render-pipelines.universal 17.7.0`, активный ассет `Assets/Settings/PC_RPAsset.asset`, Linear color space. Pipeline не менялся; Unity 7 сам мигрировал `PC_RPAsset`, `Mobile_RPAsset`, `DefaultVolumeProfile`, `UniversalRenderPipelineGlobalSettings` (см. раздел 5) |
| Ввод | `activeInputHandler = 1` (только Input System), `com.unity.inputsystem 7.0.0`. Не менялся |
| Пакеты, важные для задачи | `ugui 7.0.0`, `timeline 7.0.0`, `ai.navigation 2.0.17`, `test-framework 1.9.0`, `modules.uielements`. Cinemachine нет |
| Изменение пакетов | Удалён `com.unity.visualscripting 1.9.13`: не компилируется на Unity 7 (`MemberMetadata.cs`, CS1929), нигде не используется. Новых пакетов не добавлено. `Packages/manifest.json` не отслеживается git (`**/[Pp]ackages/*`), копия исходного файла сохранена вне репозитория |
| Build Settings | Не менялись, сцена в сборку не добавлялась |
| C# | Проект и тесты собираются без ошибок на Unity 7; код не использует возможности выше C# 9 |

## 2. Сводка по пакам

Лицензионные доказательства — только локальные файлы в папках паков. «Free edition» подтверждается сравнением числа файлов с числом в `ASSET_REGISTER.csv` (колонка `page_count_note`).

| Пак | Локальный путь (`Assets/ThirdPartyAssets/…`) | Лицензия (локальное доказательство) | Edition / объём | Используется в прототипе |
|---|---|---|---|---|
| Ultimate House Interior Pack | `Packs/Ultimate House Interior Pack - June 2020-…-001/` | CC0 1.0, `License.txt` | 123 FBX = полный пак (страница: 123); OBJ/MTL/.blend владелец убрал из проекта | Bed_King, NightStand_1 |
| Ultimate Modular Men | `Characters/Ultimate Modular Men- Feb 2022-…-001/` | CC0 1.0, `License.txt` | 11 персонажей, 72 FBX | Casual_Hoodie (персонаж A) |
| Ultimate Modular Women | `Characters/Ultimate Modular Women - April 2022-…-001/` | CC0 1.0, `License.txt` | 10 персонажей, 66 FBX | Casual (персонаж B) |
| Downtown City MegaKit [Standard] | `Packs/Downtown City MegaKit[Standard]/` | CC0 1.0, `License_Standard.txt` | 153 FBX из 315 в полном паке (бесплатное подмножество) | асфальт, тротуар, фасад, кашпо, столбик, люк |
| Stylized Nature MegaKit [Standard] | `Packs/Stylized Nature MegaKit[Standard]/` | CC0 1.0, `License_Standard.txt` | 68 FBX из 116 (бесплатное подмножество) | дерево CommonTree_1, куст Bush_Common_Flowers |
| Sushi Restaurant Kit | `Packs/Sushi Restaurant Kit - May 2023/` | CC0 1.0 по странице пака (проверено 08.12.2026), `License.txt` | 117 FBX (страница: 108; расхождение не объяснено) | оболочка квартиры и основная мебель |
| Ultimate Food Pack | `Packs/Ultimate Food Pack - Oct 2019-…-001/` | CC0 1.0, `License.txt` | 103 FBX = полный пак | не используется |
| Universal Animation Library [Standard] | `Animations/Universal Animation Library[Standard]/` | CC0 1.0, `License.txt` | 2 FBX, 43 клипа (полный пак: 120+) | не используется (другой скелет, см. 4) |
| Universal Animation Library 2 [Standard] | `Animations/Universal Animation Library 2[Standard]/` | CC0 1.0, `License.txt` | не аудирован | не используется |
| Kenney: ui-pack, cursor-pack, game-icons, input-prompts 1.5, particle-pack, аудио | `UI/`, `Effects/`, `Audio/SFX/` | CC0, локальные `License.txt` | не аудированы | не используются |
| Particle Pack (Unity Technologies) | `Effects/UnityTechnologies/ParticlePack/` | Standard Unity Asset Store EULA (Asset Store id 127325, free), `License.txt` | `EffectExamples`, `TextMesh Pro` | эффекты пока не используются |
| Cartoon FX Remaster FREE (JMO Assets) | `Effects/JMO Assets/Cartoon FX Remaster/` | Standard Unity Asset Store EULA, текст в `Readme Cartoon FX Remaster FREE.html` | бесплатная выборка эффектов | не используется |
| Abstraction Music Loop Bundles | `Audio/Music/` | Public Domain CC0, `_LICENSE.txt` в каждом бандле | 336 OGG | не используются |
| OpenGameArt music: Vaporware, Cozy Puzzle In-Game 2, First Light Particles, Forget Me Not | `Audio/Music/Music/` | CC0 1.0 по страницам ассетов (проверено 08.12.2026), общий `License.txt` | 4 трека | не используются |
| Incompetech: Wholesome, Relaxing Piano Music, Tranquility Base | `Audio/Music/Music/` | CC BY 4.0 по карточкам треков (проверено 08.12.2026), общий `License.txt` с текстом атрибуции | 3 трека | не используются |
| Sonniss GDC 2026 Game Audio Bundle | `Audio/SFX/Sonniss.com-GDC2026-GameAudioBundle/` | royalty-free: `License - GDC Game Audio.pdf` + `Readme.txt` (проверено 08.12.2026) | не аудирован | не используется |
| Phosphor Icons | `UI/phosphor-icons/` | MIT (`LICENSE`, 2020–2024 Phosphor Icons) | 18150 SVG | не используется |
| Human Basic Motions 2.4 FREE (папка `Human Animations`) | `Animations/Human Animations/` | Standard Unity Asset Store EULA / Fab Standard License (раздел License в PDF-руководстве), `License.txt`. Автор Kevin Iglesias | 121 FBX | не используется |
| URP Dynamic Weather System 1.1.0 | `DynamicWeatherSystem/` | Standard Unity Asset Store EULA (Asset Store id 370650, издатель CCreaTuMundo, free), `License.txt` | скрипты, пресеты, пример-сцена | не используется; компилируется в текущем Editor |

Все 704 модели из `ThirdPartyAssets` загружаются без ошибок, ни один материал не битый (`null`/Error shader): 0 из 704.

## 3. Пригодные модели и размеры

Размеры — bounds в метрах при масштабе импорта 1 (`globalScale` не менялся).

| Группа | Размеры при масштабе 1 | Решение |
|---|---|---|
| Sushi Restaurant Kit | примерно вдвое крупнее человека (двери, мебель) | группа `InteriorKit` масштабируется на 0.5 |
| House Interior | Bed_King 3.06 × 3.95 × 1.21, Kitchen_Fridge высота 3.31, Door_1 высота 4.19, Couch_Medium1 4.69 м шириной: тоже 2×. Кровать после 0.5 = 1.53 × 1.98 м | кровать и тумба кладутся в `InteriorKit` (масштаб 0.5) |
| Modular Men (отдельные персонажи) | высота 1.87–1.99 м, Casual_Hoodie 1.88 м, ноги чуть ниже нуля (minY −0.04) | равномерный масштаб до 1.78 м (≈0.947) |
| Modular Women | высота 1.85–2.07 м, Casual 1.86 м (minY −0.03) | равномерный масштаб до 1.66 м (≈0.89) |
| Downtown | модули 2 × 3 м, фасадные 2.0–2.3 м шириной, толщина 0.2–0.5 м; размер в масштабе 1 м, множитель не нужен | масштаб 1 |
| Nature | деревья и кусты в метрах, масштаб 1 | масштаб 1 |

## 4. Риги, анимации и материалы

| Тема | Факт | Последствие |
|---|---|---|
| Rig персонажей | `Generic`, 62 кости, без Avatar. В каждом отдельном FBX 24 встроенных клипа `CharacterArmature\|…` (Idle, Idle_Neutral, Walk, Run, Interact, Wave и др.), у Men и Women разная длина клипов | Humanoid-ретаргет и общий Animator для двух паков не проверялись. В прототипе поза статическая: кадр 0 клипа `Idle_Neutral` записывается в сцену при сборке (`AnimationClip.SampleAnimation`), Animator Controller не создаётся |
| Универсальная библиотека анимаций | `Generic`, 65 костей, скелет `Mannequin` (не `CharacterArmature`); клипы Idle_Loop, Walk_Loop, Sitting_Idle_Loop, Interact и др. | Применить к Modular-персонажам можно только после ретаргета; не проверялось и не входит в Task 001 |
| Материалы персонажей и House Interior | URP/Lit с плоскими цветами, без текстур | Выглядят согласованно с Sushi-интерьером; текстурированные PBR-материалы Downtown (кирпич, асфальт) заметно реалистичнее: на улице стиль отличается, это решение по визуалу ждёт утверждения |
| Sushi | материал `Atlas` без текстуры | Проектный материал `M_Sushi_Atlas` (`Assets/_Project/Art/Materials`) с `Sushi_Atlas.png`, оригиналы не тронуты |
| Nature | листья без alpha-clip и с одной стороной | Проектные варианты `M_Leaves_NormalTree_Cutout`, `M_Flowers_Cutout` (alpha clip, двусторонние) |
| Downtown | у окон «fake interior» нет шейдера и текстуры в бесплатной версии | не используются, окна остаются пустыми |
| Предупреждения импорта | `Adventurer_Legs` — 340 из 745 вершин без весов; `Swat_Legs` — предупреждение о полигоне. Оба меша из раздельных наборов Men | в прототипе не используются |
| `.blend` | при первом импорте паки содержали около 270 `.blend`-файлов; без Blender Unity пишет «Blender could not be found» на каждый (100+ ошибок подряд в консоли). Позже владелец убрал папки `Blends`, OBJ и glTF; осталось 2 файла (`Mannequin_F.blend` в Universal Animation Library 2 и один в Separate Skeletal Meshes у Men) | Ошибки не влияют на FBX. Два оставшихся файла вызовут ту же ошибку при реимпорте, пока не установлен Blender. **Закрыто в разделе 8:** оба `.blend` удалены |
| Kenney SVG | при импорте векторной графики около 2000 ошибок «currentColor is not supported as a stroke/fill value» | Не влияют на PNG. Решение — вынести SVG из `Assets` или не импортировать их. **Закрыто в разделе 8:** SVG Kenney (дубли PNG) удалены |

## 5. Что изменила миграция на Unity 7 (влияет на вид сцены)

- Настройки теней URP переехали в `ShadowsVolumeOverride`; в `PC_RPAsset` остались `m_Obsolete…`.
- Включена фиксированная экспозиция (`DefaultVolumeProfile`: −1.65 EV) и глобальный профиль рендер-пайплайна с Bloom, Vignette, MotionBlur, SSAO.
- Без явных значений сцена выглядела выцветшей, поэтому профиль `VisualPrototype_VolumeProfile` задаёт экспозицию, тени и постэффекты сам и применяется глобально.

## 6. Чего не хватает

| Нужно | Статус |
|---|---|
| Кровать, диван, мебель, кухня | есть (House Interior, Sushi) |
| Два взрослых персонажа | есть (Men, Women) |
| Idle-поза | есть (встроенный клип `Idle_Neutral`) |
| Анимации быта (сон, еда, душ, компьютер) | нет; Universal Animation Library даёт часть (Sitting, Interact), ретаргета нет |
| Ретаргет клипов между скелетами | не проверен |
| Подтверждение лицензии Sushi Restaurant Kit | нет файла лицензии |
| Подтверждение лицензии Phosphor Icons, Human Basic Motions FREE, Dynamic Weather System | нет файлов лицензии |
| Блок «Бесплатные ассеты для сайта/Steam» (credits) | реестр заполнен, credits не формировались |

## 7. Реальные использованные файлы (Task 001)

Сцена `Assets/_Project/Scenes/VisualPrototype.unity` создаётся только билдером `LifeSim/Prototype/Build Visual Prototype`. Слоты хранятся в `Assets/_Project/Settings/Prototype/VisualPrototypeConfig.asset`; значения по умолчанию — в `VisualPrototypeConfig.cs`.

| Слот | Файл |
|---|---|
| Полы, стены, окна, двери | `Sushi Restaurant Kit/Environment/FBX/Floor_Wood, Floor_Kitchen1, Wall_Normal, Wall_Door, Wall_Shoji` |
| Мебель | `Environment_Sofa, Environment_Table, Environment_Chair1, Environment_Chair2, Environment_Fridge, Environment_Oven, Environment_Counter_Sink, Environment_Counter_End, Environment_Cabinet_Shelves, Environment_Bench` (Sushi) |
| Декор | `Decoration_Carpet, Decoration_Painting_Small, Decoration_Plant1, Decoration_Plant2, Decoration_Light` (Sushi) |
| Кровать, тумба | `House Interior/FBX/Bed_King.fbx`, `NightStand_1.fbx` |
| Персонаж A | `Modular Men/Individual Characters/FBX/Casual_Hoodie.fbx` |
| Персонаж B | `Modular Women/Individual Characters/FBX/Casual.fbx` |
| Улица | `Downtown/Exports/FBX (Unity)/` Sidewalk_Straight_3m, Street_Asphalt_6x6, Trim_FirstFloor_Window_001, DoorFrame_Wooden, Brick_Window_Square_Single, Cornice_Brick_Center, Sidewalk_Planter, Prop_Bollard, Prop_ManholeCover |
| Растения | `Stylized Nature MegaKit/FBX (Unity)/CommonTree_1.fbx`, `Bush_Common_Flowers.fbx` |

## 8. Очистка импорта (07.12.2026, по запросу владельца)

Удалено только то, что явно не подходит игре (спокойный реалистичный симулятор жизни, PC/Steam, музыка без вокала и эпики — AUDIO_VFX.md, SUPPORT_ASSETS.md) или дублирует нужное. Перед удалением проверены GUID: ни сцены, ни материалы, ни код, ни настройки проекта не ссылались на удалённые файлы (0 ссылок из 216 просмотренных текстовых ассетов). Первым проходом затронуто 45 810 файлов (с `.meta`), около 2,4 ГБ; вторым ещё 75 файлов, около 1,4 ГБ. В git-индексе все файлы, кроме одного (`particlePack_samples.unitypackage`), остались: восстановление `git restore -- <путь>`, пока не выполнен `git add -A` или `git rm`.

| Что | Причина | Результат |
|---|---|---|
| Sonniss GDC 2026: 46 из 125 наборов (оружие, ближний бой, трейлерные удары/бумы/тревоги, sci-fi, хоррор, призраки, монстры, динозавры, магия и фэнтези, аниме, шутер/tower defense, мультяшные звуки, голоса детектива и полицейского, судоверфь, экстремальный ветер, разряд, глитчи) | Не соответствуют тону и сеттингу | Осталось 79 наборов (после второго прохода 66); лицензионный PDF сохранён |
| Музыка Abstraction: бандл `chiptune` целиком и треки с тегами `chiptune`, `spooky`, `dnb` из остальных бандлов (теги из `song_browser`) | Чиптюн, хоррор и drum-and-bass не вписываются в «мягкое фортепиано/гитара» | Удалено 58 файлов; остальное не прослушивалось, выбор треков по-прежнему после прослушивания |
| Ultimate Modular Men: King, SpaceSuit, Swat, Horse, Weapons (в трёх наборах файлов: Individual, Humanoid Rig, Separate) | Король, космонавт, спецназ, лошадь, оружие | Осталось 8 персонажей, 51 FBX |
| Ultimate Modular Women: Witch, Soldier, SciFi, Medieval, Sword, Gun | Ведьма, солдат, sci-fi, средневековье, оружие | Осталось 6 персонажей, 40 FBX |
| Phosphor Icons: веса `bold`, `duotone`, `light`, `thin` (PNG, SVG, SVGs Flat, Fonts) | SUPPORT_ASSETS.md планирует только Regular и Fill | Осталось `regular` и `fill`, около 9 000 файлов вместо 27 000 |
| Kenney Input Prompts: Meta Quest, Nintendo (Gamecube, Wii, WiiU, Switch, Switch 2), Playdate, Touch, Valve Index, Steam Frame | Целевая платформа — ПК и Steam; Keyboard & Mouse, Xbox, PlayStation, Steam Controller, Steam Deck, Generic, Flairs оставлены | 1 742 файла вместо 4 667 |
| Все `.svg` в `kenney_ui-pack`, `kenney_cursor-pack`, `kenney_input-prompts` | Дубли PNG; давали около 2000 ошибок импорта `currentColor`; SUPPORT_ASSETS.md предписывает PNG | PNG не тронуты |
| Kenney Particle Pack: `muzzle_*`, `magic_*` | Дульные вспышки и магия | Осталось 163 PNG; `.unitypackage` с примерами удалён как архив, он был не в индексе git и восстанавливается только повторной загрузкой CC0-пакета |
| `HumanBasicMotionsFREE_BlenderFiles.zip`, `Humans_master.blend`, `Mannequin_F.blend` | Архив и исходники Blender; Blender не установлен | Ошибки «Blender could not be found» при реимпорте уходят |

### Второй проход (по подтверждению владельца)

| Что | Размер | Результат |
|---|---|---|
| Sonniss: Volleyball Match Ambience, Rocky Coast of Norway, Highlands of Norway, German Train Collection, Campfire FX (два набора), Fireworks Ambience, мотоциклы Honda и Kawasaki, Mad Mustang Mercury, Wire Cars, Toy Quadcopter, Car Interior Driving Ambience (13 наборов, 75 файлов) | около 1,4 ГБ | Удалено; 0 ссылок из проекта. Fireworks FX оставлен. В Sonniss осталось 66 наборов, около 4,1 ГБ |

### Третий проход (по запросу владельца, по названиям файлов)

Критерий: GDD (пешеходный район, дом, квартиры, кафе, сквер, магазин, небольшой офис), без транспорта, питомцев и экзотики. Перед удалением проверены GUID: 0 ссылок из 747 текстовых ассетов. Все удалённые файлы Sonniss есть в git (`git restore -- <путь>`), либо их можно скачать заново из бесплатного бандла.

| Что | Причина | Размер |
|---|---|---|
| Sonniss, наборы целиком: Antique Luggage, Antique Small Metals, Antique Telephone, Antique Typewriter, British Police Radio, Car Foley, Dog Vocalisations, Christmas Cracker, Instrument Case, Saxophone, Medical Thermometer, Scratch Card, Velcro, Music Boxes | Старинные приборы, полиция, машина, собака, праздничные и узкие предметы вне сеттинга | около 70 МБ |
| Sonniss, транспорт: Epic Basic Transportation, Grand Central Station, The Commute, Cinematic System & UI Feedback (sci-fi), Interface & Infographics | Самолёт, лодка, поезда, вокзал; sci-fi UI | около 360 МБ |
| Sonniss, языковые и спортивные толпы: Spanish Crowds, Spanish Wallas, Sonik Urban Life, Jake Fielding British Walla, Swimming Pool Ambience (водное поло), Epic Fake Advertisements, Epic HD Game Materials | Узнаваемый чужой язык, матч, военное объявление; дубли городского фона | около 760 МБ |
| Sonniss, погода: Back Garden Storm, Chimney Wind, Stormy Night, Texas Storm, 2 файла сильного ветра и град в Noisery и Jake Fielding | Дубли штормов; в `DynamicWeatherSystem/Audio` есть свои циклы дождя и ветра; оставлены дождь снаружи и внутри, гром, парк | около 560 МБ |
| Sonniss, отдельные файлы: рождественские колокола и сани, вопросы зрителя в кино, Magic Creation, Bird Flutes, Readout Thin Long, рулетка и пружина (HD Lock), круизная толпа, метро, пейнтбол, стройка Baltimore, джунгли, лягушка, ветер Synthesized Nature, «Deep Fridge Hum», поезд Pass By | Магия, мультфильм, джунгли, война, дубли | около 380 МБ |
| Четыре пустые папки Sonniss (Casino Cards, TheWorkRoom: Flip Flops, Nigerian Walla, South African Walla) и их `.meta` | Содержимое удалено ранее | 0 |
| `Effects/JMO Assets/Cartoon FX FREE (old legacy effects).unitypackage` | Архив легаси-эффектов; Cartoon FX Remaster остался; файла не было в git | 3 МБ |

Итого около 2,1 ГБ, 55 позиций. В Sonniss осталось 30 наборов и 73 звуковых файла, около 1,8 ГБ. Не тронуты Kenney-наборы звука, `Particle Pack` (демо-сцена ссылается на Magic, Weapon и Goop Effects), музыка.

Дополнительно по подтверждению владельца удалён `Sonic Bat - Bars & Restaurants Ambience/SBbra_Shopping Mall Food Court B 001.wav` (около 370 МБ, 0 ссылок, файл есть в git); остался `SBbra_Bar E 001.wav`. В Sonniss осталось 72 звуковых файла, около 1,4 ГБ.

Оставлены, но спорны (нужно прослушивание): Epic Urban Life Exteriors и детская площадка в Crowds Walla (около 270 МБ), Antique Clocks (66 МБ), Fireworks FX, Church Bells.

### Не удалено, нужно прослушивание

Остальная музыка Abstraction (около 270 треков, около 800 МБ): оставить 4–6 подходящих после прослушивания.

### Четвёртый проход (по запросу владельца, 07.12.2026): демо-материалы, руководства и превью паков

Критерий: файлы, которые не нужны игре и не участвуют в её сценах, материалах и коде, — демонстрационные сцены и их содержимое, руководства, превью, служебные ссылки. Лицензии сохранены. Файлы, где вместе с инструкцией есть текст лицензии (`Sonniss Readme.txt`), и PDF-руководство Human Basic Motions оставлены: в PDF есть раздел об условиях использования, а локального файла лицензии у пака нет, поэтому удалять его нельзя.

Перед удалением проверены GUID: 217 GUID первого набора и ещё 91 GUID демо-кластера Particle Pack — 0 ссылок из `Assets` и `ProjectSettings` (у кластера — 0 ссылок и за пределами папки пака). После удаления контрольный скан `AssetDatabase.GUIDToAssetPath` по 506 текстовым ассетам: 23 «висячих» GUID, все они были до этой очистки (шаблонные настройки URP и материалы JMO/Particle Pack, у которых в бесплатной версии нет части текстур и шейдеров); ни один не связан с удалённым. Новых ошибок импорта в консоли нет.

| Что удалено | Результат |
|---|---|
| Превью паков: `Preview_1…3.jpg` (Downtown), `Preview_1…4.jpg` (Stylized Nature), `Preview.jpg` и `Sushi_Atlas_Help.png` (Sushi), `Preview.png` (Food), `Preview.jpg` (House Interior), `Preview.png` (Kenney Particle Pack) | `Sushi_Atlas.png` не тронут, он используется `M_Sushi_Atlas` |
| `Downtown City MegaKit[Standard]/Textures/Unreal-Normals/` | Нормали для Unreal; Unity-варианты `T_*_Normal.png` в `Textures/` остались |
| `Human Animations/Unity Demo Scenes/` (демо-сцена, материалы, текстуры, демо-скрипт, шейдер) и `Scripts/UpperBodyAnimations-SpineProxy.url` | FBX и клипы Human Basic Motions не тронуты, PDF-руководство сохранено |
| UAL и UAL2: `README.txt`, `Female Mannequin/README.txt`, `Unity_Setup.png`, `Unreal_Setup.png`, `Godot_Setup.png`, `Unreal-Godot/` (два `.glb`-дубля) | `License.txt`, FBX и клипы остались |
| Cartoon FX Remaster: `Demo Assets/` (Kino Bloom, Demo UI, post-process, демо-сцена `CFXRF Demo.unity`), `Welcome Screen/`, `CFXR Prefabs/Texts/_Make your own text effect.txt` | Все эффекты (`CFXR Prefabs`, `CFXR Assets`) остались; `Kino Bloom License.txt` и `Readme Cartoon FX Remaster FREE.html` (в нём условия лицензии) сохранены |
| Particle Pack: `TutorialInfo/`, `Readme.asset`, `Scenes/` (демо-сцена и её профиль), `Shared/` (демо-окружение, `Player`, `WorldSpaceLabel`, спрайты-подсказки, демо-скрипты, рампы), `Settings/` (варианты URP-пайплайна пака), `EffectExamples/Misc Effects/Prefabs/Readme_Dissolve_Respawn_.txt` | Все `EffectExamples` (эффекты, материалы, текстуры) остались; проверено, что на `Shared/` и `Settings/` ничего вне пака не ссылалось. `TextMesh Pro/` не тронут: это единственный `TMP Settings` в проекте |
| Dynamic Weather System: `Documentation/` (5 md), `Example/` (демо-сцена), `Runtime/Demo/WeatherDemoUI.cs` | Скрипты, пресеты и аудио остались; `WeatherDemoUI` нигде не использовался |
| Аудио: музыкальные `_README.txt` (11), `_TROUBADECK_INFO.txt`, `*Metadata*.png/jpg` (22), `Preview.ogg` Kenney (3), Kenney `.url`-ссылки на сайт и Patreon | `_LICENSE.txt` в каждом музыкальном бандле, треки и `License - GDC Game Audio.pdf` остались; `Sonniss Readme.txt` с текстом лицензии восстановлен |
| `Effects/kenney_particle-pack/Preview.png` и `UI/**/Overview.html`, `Preview*.png`, `.url` | `License.txt` и PNG-иконки остались |
| Персонажи Ultimate Modular Men/Women: `Preview.jpg`, `How To Use.txt` | `License.txt`, FBX и материалы остались |
| 19 пустых папок Kenney (`Vector` и её подпапки, `Unity samples`) с их `.meta` | Остались от предыдущих проходов, содержимого не было |

Итого 272 ассета (112,6 МБ), вместе с `.meta` — 603 файла. Все удаления есть в git-индексе: восстановление `git restore -- <путь>`, пока не выполнен `git add -A` или `git rm`.

### Лицензии сторонних паков: подтверждены и записаны (08.12.2026)

До этой даты в четырёх папках не было файла лицензии. Источники проверены на страницах авторов и издателей, рядом с паками добавлены текстовые `License.txt`.

| Пак | Автор / издатель | Лицензия | Источник | Файл |
|---|---|---|---|---|
| Sushi Restaurant Kit | Quaternius | CC0 1.0 (страница пака: 108 моделей, май 2023) | https://quaternius.com/packs/sushirestaurantkit.html | `Packs/Sushi Restaurant Kit - May 2023/License.txt` |
| Human Basic Motions 2.4 FREE | Kevin Iglesias | Standard Unity Asset Store EULA / Fab Standard License | раздел License в `Human Basic Motions 2.4 FREE.pdf`; https://www.keviniglesias.com/#license | `Animations/Human Animations/License.txt` |
| URP Dynamic Weather System 1.1.0 | CCreaTuMundo, Asset Store id 370650 | Standard Unity Asset Store EULA, free | https://assetstore.unity.com/packages/tools/particles-effects/urp-dynamic-weather-system-370650 | `DynamicWeatherSystem/License.txt` |
| Particle Pack 3.3 | Unity Technologies, Asset Store id 127325 | Standard Unity Asset Store EULA, free | https://assetstore.unity.com/packages/vfx/particles/particle-pack-127325 | `Effects/UnityTechnologies/ParticlePack/License.txt` |

Phosphor Icons добавлять не потребовалось: `UI/phosphor-icons/LICENSE` уже содержал MIT (2020–2024 Phosphor Icons). Cartoon FX Remaster FREE содержит условия лицензии в `Readme Cartoon FX Remaster FREE.html` (Standard Unity Asset Store EULA, Appendix 1). Полный текст EULA: https://unity.com/legal/as-terms.

Оговорка по Sushi Restaurant Kit: страница пака указывает CC0, при этом общая лицензия Quaternius (QAL v1.0 от 28.08.2026) распространяется на более поздние релизы и по её тексту не имеет обратной силы; оба варианта разрешают коммерческое использование без указания автора и запрещают перепродажу самих ассетов.

Для Asset Store-ассетов файл фиксирует лицензию и страницу, но не заменяет подтверждение получения из аккаунта: при подготовке релиза (Task 095) сохранить историю загрузок или бесплатного получения.

Все четыре файла импортированы Unity как `TextAsset`, `.meta` созданы редактором; дубликатов GUID в проекте нет (16 268 мета-файлов). Подробности: `OutOfPlan_AssetLicenses_Report.md`.

### Полная проверка лицензий (08.12.2026)

Проверены все импортированные сторонние материалы, а не только паки без локального файла. Итог: у каждой группы ассетов в `Assets/ThirdPartyAssets` есть локальная лицензия или её текст в документации пака.

- Quaternius (8 импортированных паков): House Interior, Modular Men, Modular Women, Downtown City MegaKit, Stylized Nature MegaKit, Universal Animation Library, Universal Animation Library 2, Ultimate Food Pack — CC0 1.0, `License.txt`/`License_Standard.txt`; Sushi Restaurant Kit — CC0 по странице пака, `License.txt`.
- Kenney (10 импортированных паков): ui-pack, cursor-pack, game-icons, input-prompts 1.5, particle-pack, impact-sounds, interface-sounds, music-jingles, rpg-audio, ui-audio — CC0, `License.txt`/`license.txt`.
- Анимации и эффекты: Human Basic Motions 2.4 FREE — Asset Store EULA / Fab Standard License (`License.txt` и PDF), Cartoon FX Remaster Free — Asset Store EULA (текст в `Readme Cartoon FX Remaster FREE.html`), Kino Bloom — MIT (`Kino Bloom License.txt`), Particle Pack — Asset Store EULA (`License.txt`).
- Звук: Sonniss GDC Game Audio Bundle — royalty-free (`License - GDC Game Audio.pdf`, `Readme.txt`), Abstraction Music Loop Bundles — CC0 (`_LICENSE.txt` в каждом из 11 бандлов).
- UI: Phosphor Icons — MIT (`LICENSE`), шрифты внутри паков Kenney покрыты их CC0.

Шрифты проекта: `_Project/Art/Fonts/…` — Noto Sans, Nunito, Nunito Sans распространяются по OFL, рядом лежат `OFL.txt` и `README.txt`; LiberationSans в `ParticlePack/TextMesh Pro/Fonts` — OFL; иконочные шрифты Phosphor — MIT. Сам TextMesh Pro в этой папке — Unity Companion License v1.4, ссылка добавлена в `ParticlePack/License.txt`.

`ASSET_REGISTER.csv`: 35 строк, 27 со статусом `LICENSE_FILE_PRESENT`; оставшиеся 8 (`Ultimate Furniture Pack`, `Furniture Pack`, `Modular Streets`, `Buildings Pack`, `Ultimate Buildings Pack`, `Ultimate Stylized Nature`, `Cars Pack`, `Universal Base Characters`) в проект не импортированы, поэтому локального файла у них нет и не требуется — они остаются на уровне проверенной страницы.

Проверка: после `AssetDatabase.Refresh()` `unity command console status` — `compilationFailed: false`, 0 ошибок консоли; дубликатов GUID нет (16 407 мета-файлов). Правки только текстовые, тесты не запускались.

### Kenney Furniture Kit 2.0 (Task 018, 08.12.2026)

Импортирован по решению владельца в `Assets/ThirdPartyAssets/Packs/Kenney Furniture Kit/`: 140 FBX и `License.txt` (CC0 1.0, https://kenney.nl/assets/furniture-kit). Архив вне репозитория (5 130 729 байт, SHA-256 `e67652d0932cee41683f74711c03d3e192a2af9979ef8e6b237711f5482d46b0`). Оригиналы моделей не менялись, кроме настройки `globalScale = 0,2` в импортёре использованных FBX. Материалы URP/Lit, розовых нет. Префабы: `Assets/_Project/Prefabs/Furniture/`. Подробности: `Task018_Report.md`.
