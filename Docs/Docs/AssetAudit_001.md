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
| Kenney: ui-pack, cursor-pack, game-icons, input-prompts 1.5, particle-pack, audio | `UI/`, `Effects/`, `Audio/SFX/` | CC0, локальные `License.txt` | аудирован только выбранный `click1.ogg`; остальные файлы не аудированы | `click1.ogg` подключён как клик UI (AUD-13) |
| Particle Pack (Unity Technologies) | `Effects/UnityTechnologies/ParticlePack/` | Standard Unity Asset Store EULA (Asset Store id 127325, free), `License.txt` | `EffectExamples`, `TextMesh Pro` | эффекты пока не используются |
| Cartoon FX Remaster FREE (JMO Assets) | `Effects/JMO Assets/Cartoon FX Remaster/` | Standard Unity Asset Store EULA, текст в `Readme Cartoon FX Remaster FREE.html` | бесплатная выборка эффектов | не используется |
| Abstraction Music Loop Bundles | `Audio/Music/` | Public Domain CC0, `_LICENSE.txt` в каждом бандле | 336 OGG | не используются |
| OpenGameArt music: Vaporware, Cozy Puzzle In-Game 2, First Light Particles, Forget Me Not | `Audio/Music/Music/` | CC0 1.0 по страницам ассетов (проверено 08.12.2026), общий `License.txt` | 4 трека | не используются |
| Incompetech: Wholesome, Relaxing Piano Music, Tranquility Base | `Audio/Music/Music/` | CC BY 4.0 по карточкам треков (проверено 08.12.2026), общий `License.txt` с текстом атрибуции | 3 трека | не используются |
| Sonniss GDC 2026 Game Audio Bundle | `Audio/SFX/Sonniss.com-GDC2026-GameAudioBundle/` | royalty-free: `License - GDC Game Audio.pdf` + `Readme.txt` (страница и локальные условия проверены 27.12.2026) | выбраны 2 файла; остальной bundle не аудирован | перелистывание страниц для `read`, ambience городского участка (AUD-13) |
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

Все пять добавленных файлов (четыре пака и общий `License.txt` для музыки) импортированы Unity как `TextAsset`, `.meta` созданы редактором; дубликатов GUID в проекте нет (16 619 мета-файлов на 09.12.2026). Подробности: `../Archive/OutOfPlan_AssetLicenses_Report.md`.

### Полная проверка лицензий (08.12.2026)

Проверены все импортированные сторонние материалы, а не только паки без локального файла. Итог: у каждой группы ассетов в `Assets/ThirdPartyAssets` есть локальная лицензия или её текст в документации пака.

- Quaternius (9 импортированных паков): House Interior, Modular Men, Modular Women, Downtown City MegaKit, Stylized Nature MegaKit, Universal Animation Library, Universal Animation Library 2, Ultimate Food Pack — CC0 1.0, `License.txt`/`License_Standard.txt`; Sushi Restaurant Kit — CC0 по странице пака, `License.txt`.
- Grab3D: выбрано 8 моделей Food и 3 модели Props, CC0 1.0 (`License.txt` в паке/папке каждой модели). В исходном объёме Task 018 использовались три Props; последующее расширение по запросу владельца использует также все восемь Food-моделей, см. дополнение 09.12.2026 ниже. Отдельная регистрация и SHA-256 — ниже.
- Kenney (12 импортированных паков): ui-pack, cursor-pack, game-icons, input-prompts 1.5, particle-pack, impact-sounds, interface-sounds, music-jingles, rpg-audio, ui-audio, furniture-kit, food-kit — CC0, `License.txt`/`license.txt`.
- Анимации и эффекты: Human Basic Motions 2.4 FREE — Asset Store EULA / Fab Standard License (`License.txt` и PDF), Cartoon FX Remaster Free — Asset Store EULA (текст в `Readme Cartoon FX Remaster FREE.html`), Kino Bloom — MIT (`Kino Bloom License.txt`), Particle Pack — Asset Store EULA (`License.txt`).
- Звук: Sonniss GDC Game Audio Bundle — royalty-free (`License - GDC Game Audio.pdf`, `Readme.txt`), Abstraction Music Loop Bundles — CC0 (`_LICENSE.txt` в каждом из 11 бандлов).
- Музыка в `Audio/Music/Music`: OpenGameArt (The Cynic Project, MintoDog, Yoiyami, Kistol) — CC0 1.0; Kevin MacLeod (Wholesome, Relaxing Piano Music, Tranquility Base) — CC BY 4.0; общий `License.txt` содержит источники и обязательный текст атрибуции.
- UI: Phosphor Icons — MIT (`LICENSE`), шрифты внутри паков Kenney покрыты их CC0.

Шрифты проекта: `_Project/Art/Fonts/…` — Noto Sans, Nunito, Nunito Sans распространяются по OFL, рядом лежат `OFL.txt` и `README.txt`; LiberationSans в `ParticlePack/TextMesh Pro/Fonts` — OFL; иконочные шрифты Phosphor — MIT. Сам TextMesh Pro в этой папке — Unity Companion License v1.4, ссылка добавлена в `ParticlePack/License.txt`.

`ASSET_REGISTER.csv`: после расширения Task 018 — 42 строки, у 34 есть локальный файл лицензии (32 `LICENSE_FILE_PRESENT` + 2 строки UAL/UAL2 с дополнением Task 017); оставшиеся 8 (`Ultimate Furniture Pack`, `Furniture Pack`, `Modular Streets`, `Buildings Pack`, `Ultimate Buildings Pack`, `Ultimate Stylized Nature`, `Cars Pack`, `Universal Base Characters`) в проект не импортированы, поэтому локального файла у них нет и не требуется — они остаются на уровне проверенной страницы.

Проверка: после `AssetDatabase.Refresh()` `unity command console status` — `compilationFailed: false`, 0 ошибок консоли; дубликатов GUID нет (16 619 мета-файлов на 09.12.2026). Правки только текстовые, тесты не запускались.

### Kenney Furniture Kit 2.0 (Task 018, 08.12.2026)

Импортирован по решению владельца в `Assets/ThirdPartyAssets/Packs/Kenney Furniture Kit/`: 140 FBX и `License.txt` (CC0 1.0, https://kenney.nl/assets/furniture-kit). Архив вне репозитория (5 130 729 байт, SHA-256 `e67652d0932cee41683f74711c03d3e192a2af9979ef8e6b237711f5482d46b0`). Оригиналы моделей не менялись, кроме настройки `globalScale = 0,2` в импортёре использованных FBX. Материалы URP/Lit, розовых нет. Префабы: `Assets/_Project/Prefabs/Furniture/`. Подробности: `Task018_Report.md`.

### Grab3D CC0 Props (Task 018, 09.12.2026)

По отдельному разрешению владельца три уже присутствовавшие модели использованы как ограниченное исключение из общего семейства Quaternius. Источник: https://grab3d.com/; модели бесплатны по CC0 1.0, без требования атрибуции. Локальные лицензии сохранены рядом с каждой моделью; лицензии указывают на процедурное создание без генеративного ИИ для геометрии и текстур, с AI-assisted Blender scripts. `phone_basic`, `clock_wall` и `cash_register` имеют проверенные префабы, GUID и записи лицензий в `GameData/AssetBindings.csv`; проверка `FurnitureAssetsTests` подтверждает размер/опору, рендереры, материалы и якоря. Проверка внешнего вида в сцене и взаимодействий не выполнялась.

| Файл | SHA-256 |
|---|---|
| `Grab3D CC0 Props/Smartphone/smartphone.fbx` | `d9127b22af4437ef5c65188a741dc58615f4a5d4a2b8e46e33856c123c52b00f` |
| `Grab3D CC0 Props/Wall Clock/wall-clock.fbx` | `63c7bb2d35ab93e6f4fe6c8918cf4f8b6acb8b6601d15e994ad5145167703929` |
| `Grab3D CC0 Props/Cash Register/cash-register.fbx` | `a3cf76ccac71bddb80f9a1c804d113bcc5f5030f5e5d61c8d1d42120d7ad1cd3` |

Отдельная страница Wall Clock: https://grab3d.com/models/furniture/wall-clock. Для остальных Props в реестре указан сайт автора; отдельные страницы моделей не подтверждались. SHA-256 восьми Grab3D Food FBX записаны ниже; в исходном объёме Task 018 они служили только provenance-аудиту. Дополнение 09.12.2026 фиксирует одобренное владельцем расширение, которое связывает эти модели с Food-префабами.

| Файл | SHA-256 |
|---|---|
| `Grab3D CC0 Food/coffee-cup-saucer.fbx` | `8cddd54c06386d4f6bf4ed8f31b9e22d36420d9e7872cb760fe640a4242fe22b` |
| `Grab3D CC0 Food/juice-carton.fbx` | `505e9bcff3ae86389005e41b28fb186ee974fe034298ed2b997710a0c6b424eb` |
| `Grab3D CC0 Food/milk-bottle.fbx` | `9d04b0ecbeed250b14f875811988bb36e175fb79dd253da18fab657ccff6661c` |
| `Grab3D CC0 Food/pasta-plate.fbx` | `785021712864f3fb67a381fe61b1dbc0d985f0811abaac60c2e26527c7fabea0` |
| `Grab3D CC0 Food/potato.fbx` | `37a2ac351b30b971923b8c7b5be4e16846b1d9f829d80b41fc4e42292a6b141b` |
| `Grab3D CC0 Food/salad-bowl.fbx` | `b0b7d9be32ca437fccfded5b438514216a67244b7e1b3cb1c9d8cabbf882ab26` |
| `Grab3D CC0 Food/tea-cup.fbx` | `beebf4839c0966366bd1ccac4ceb07699dea5baa2e4a4ea47625df8a75192c43` |
| `Grab3D CC0 Food/water-bottle-pack.fbx` | `42d1a8cd18d00ae1440b6a394c940094b82f77d0474e402c667638292f6f6e22` |

### Дополнение Task 018 по запросу владельца (09.12.2026)

Владелец расширил завершённую задачу до всех 85 demo-строк `AssetBindings.csv`. Результат: 77 `VERIFIED`, 8 документированных `UNVERIFIED` исключений. Из них 41 `Items.csv` и 21 `Food.csv` имеют подтверждённые binding-строки; для одежды подтверждены 15 prefabs, семь записей оставлены без GUID. `runtime_gate=disabled_until_asset_validation` — metadata, не runtime-блокировка.

| Набор / модель | Использование | Лицензия / файл |
|---|---|---|
| Kenney Food Kit 2.0, выбранный `sandwich.fbx` (47 888 байт) | `Food.csv/sandwich`; FBX 2.0 archive ZIP — 4 606 270 байт, полный архив оставлен вне репозитория | CC0 1.0, `Assets/ThirdPartyAssets/Packs/Kenney Food Kit/License.txt`; официальный источник: https://kenney.nl/assets/food-kit |
| Kenney `Models/FBX format/Textures/colormap.png` (10 715 байт) | Материал сэндвича | Включён в тот же CC0 food pack |
| Grab3D Food, восемь FBX из таблицы SHA-256 выше | `milk`, `potato`, `water`, `juice`, `salad`, `pasta_meal`, `coffee`, `tea`; не подменяют сухую пасту | CC0 1.0, отдельный `License.txt` |
| Quaternius Modular Men, 62-bone modular meshes | 15 clothing prefabs для `tee_basic`, `hoodie`, `jeans`, `trousers`, `sneakers` и цветовых вариантов; 10 изолированных проектных материалов | CC0 1.0, существующая лицензия пака; исходные FBX/материалы не изменялись |

SHA-256 Kenney: архив `CDAD90853682499B94C9FDA2F87678B24BFD8F3264E0ED323F6B6A27FD7C6F6F`; `sandwich.fbx` `74c3aa11cc233de240da7713af381456756ad85bc77c342f2060ff015a772591`; `colormap.png` `75baf74d9483a0fc56ac21ceba346fbe16fc24a2a1bf0524c53e6bbe802e1153`; `License.txt` `32a081c2035dd4db47d850c83244da048165f0e53d71c076b76c1afc0590bc7f`.

Исключения: сухая `pasta`; `shirt_basic` и его два цветовых варианта, `polo`, `tee_long`, `sweatshirt`, `joggers`. Структурные EditMode-проверки PASS; временный clothing-preview подтвердил отображение сегментов без розовых материалов, но пригодность/посадка и визуальное утверждение владельца NOT RUN. Runtime-экипировка и игровые действия NOT RUN. Число 704 моделей в разделе 2 — исторический срез от 07.12.2026; общий текущий model total после последующих импортов не пересчитывался.

## Персонажи Microsoft Rocketbox (24.12.2026)

- Источник: https://github.com/microsoft/Microsoft-Rocketbox, коммит `0943055d`, MIT, `LICENSE.md` рядом с моделями. 115 FBX, 671 текстура, около 940 МБ.
- `Tools/Characters/prepare_rocketbox.py` переводит исходные TGA в JPG и PNG; карты блеска и морщин не взяты. Исходные архивы лежат вне репозитория.
- Состав: 4 ребёнка, взрослые в повседневной одежде, профессии (врачи, полиция, пожарные, строители, повара, офис, спорт). Подростков, пожилых версий тех же людей и сменной одежды нет. На части одежды есть рисунки и надписи, на бренды не проверены (AUD-55).
- Удалены Ultimate Modular Women целиком и Ultimate Modular Men, кроме `License.txt` и пяти FBX, из которых собраны 15 префабов одежды.

## Режим «Выживание»: остров (SUR-02, 24.12.2026)

Папки проверены по именам файлов, движения сняты в Unity, страницы авторов прочитаны 24.12.2026. Состав наборов Quaternius виден только на превью. **Ничего не скачано**: выбор за владельцем.

### Лагерь и плот

| Нужно (SURVIVAL_MODE §6) | Есть в проекте | Чем закрыть |
|---|---|---|
| Костёр | огонь и дым: `CFXR Fire`, `MediumFlames`, `SmokeEffect` | дрова: Quaternius Survival Pack |
| Навес | — | Kenney Survival Kit: деревянные каркасы (превью) |
| Лежак | — | Kenney Survival Kit: спальник (превью) или своя сборка |
| Палатка, рюкзак | — | Survival Pack |
| Верстак | `table` из Kenney Furniture не похож | Kenney Survival Kit |
| Сборник воды, сушилка | — | **пробел**: своя сборка из брёвен, ткани, ведра |
| Склад | `cardboardBoxClosed` не подходит | ящики и бочки Kenney Survival Kit, Pirate Kit |
| Стол для карты | `Environment_Table` (Sushi Kit), сверить вид | — |
| Мачта приёмника | — | **пробел**: шест и провод, своя сборка |
| Фонарь | — | в Survival Pack ручной фонарик; старой лампы нет, **пробел** |
| Плот по частям | — | брёвна, доски и парус Pirate Kit, своя сборка |
| Топор, нож, лопата, факел, вёсла, компас, радио, батарейки | `radio`, `Knife` | Survival Pack |
| Удочка | — | **пробел**: своя простая модель |

### Место и станция

| Нужно | Есть | Чем закрыть |
|---|---|---|
| Пальмы | — | Pirate Kit (3 на превью) или Ultimate Nature |
| Камни, кусты, трава, сухие деревья | Stylized Nature MegaKit | береговые скалы: Pirate Kit |
| Вода | шейдера нет | см. варианты |
| Гидросамолёт и обломки | — | **пробел**: бесплатного с ясной лицензией не найдено; нужна своя модель, сразу разбитая |
| Маяк | — | свой из модулей; запасной вариант — Arill Studio Lighthouse, FBX, CC BY 4.0 |
| Зал и грот | — | Ultimate Modular Ruins |
| Пульт, магнитофон, генератор, камертон | — | **пробел**: свои модели, это главные предметы сюжета |

### Движения

Клипы UAL 1–2 перенесены на `character_male_adult_01` и `character_female_adult_01`, по 4 кадра. Без запекания высоты тело при наклоне и посадке висит над землёй; с `loopBlendPositionY` и `keepOriginalPositionY` ступни стоят на земле. Это обязательная настройка для сборки клипов. `keepOriginalOrientation` не включать: разворачивает человека.

| Действие | Клип | Итог |
|---|---|---|
| Рубка | `TreeChopping_Loop` | PASS; кисти разведены, хват топора подогнать |
| Сбор с земли | `Farm_Harvest`, `Farm_PlantSeed` | PASS |
| Ремонт, крафт, костёр | `Fixing_Kneeling` | PASS; колено чуть ниже пола |
| Толкание балки, засова | `Push_Loop` | PASS |
| Переноска | `Walk_Carry_Loop` | PASS; сильный наклон назад, только для тяжёлого |
| Факел, фонарь | `Idle_Torch_Loop`, `Idle_Lantern_Loop` | PASS, поза стоя; для ходьбы нужна маска рук |
| Взять, открыть ящик, полить | `PickUp_Table`, `Chest_Open`, `Farm_Watering` | PASS |
| Уступ 1 м | `ClimbUp_1m` | поза PASS; подъём по высоте задаёт код |
| Сидеть, спать, плыть | готовые клипы `Household_*` | есть |
| Рыбалка, копание, молоток | — | **пробел**, см. варианты |
| Гребля | — | бесплатной не найдено; плот идёт под парусом |

Предметы в руках и плавность цикла в игре NOT RUN.

### Звук

По именам файлов; прослушивание NOT RUN.

| Нужно | Есть | Пробел |
|---|---|---|
| Костёр, дождь, гром, ветер | Sonniss `FIREBurn_Loop`, `RAINConc`, `THUN`; DynamicWeatherSystem | — |
| Рубка, удары, скрип, замок, рубильник | Kenney `chop`, `impactWood_*`, `creak*`, `metalLatch`, `switch_*` | — |
| Гул маяка, механизм | Sonniss `Electricity Hum`, `MACHMech`, `MECHLtch` | — |
| Море | только тихая вода у причала `WATRLap` | прибой |
| Эфир | — | шум и поиск волны |
| Пила | — | есть вариант |
| Капли в гроте, чайки | — | капли — **пробел** без варианта; птицы есть в записи моря |

AUD-13 использует существующие `kenney_ui-audio/Audio/click1.ogg` (CC0), Sonniss `PAPRMisc_Antique Books Flicking Through Pages 11_344 Audio_Antiques - Books.wav` (начало/завершение `read`) и `AMBTown_City Courtyard Calm Street Distant Traffic Children Playing 03_ESM_CPS.wav` (ambience Willowbrook). Городской WAV — stereo 48 kHz, длительность 172.46 s, Streaming/Vorbis quality 0.65 и load-in-background; исходный WAV не изменён. `AmbienceZone_WillowbrookMarket` размещена в центре authored market lot `(83, 0, 19)`; trigger bounds `68 × 12 × 40 m` включают 5 m запас вокруг участка. Лицензия Sonniss разрешает коммерческую синхронизацию без атрибуции, запрещает перепродажу исходников и AI training; остальные файлы bundle и ручное прослушивание NOT RUN.

### Варианты

| Что | Источник | Лицензия | Размер | Закрывает |
|---|---|---|---|---|
| Survival Pack | https://quaternius.com/packs/survival.html | CC0 | 53 модели; архив не указан | костёр, палатка, инструменты |
| Pirate Kit | https://quaternius.com/packs/piratekit.html | CC0 | 71 модель; архив не указан | пальмы, скалы, доски, парус |
| Kenney Survival Kit | https://kenney-assets.itch.io/survival-kit | CC0 1.0 | более 70 моделей, 1,8 МБ | навес, верстак, ящики |
| Ultimate Modular Ruins | https://quaternius.com/packs/ultimatemodularruins.html | CC0 | 90 моделей; архив не указан | Залы, грот |
| Ultimate Nature | https://quaternius.com/packs/ultimatenature.html | CC0 | 150 моделей | другие пальмы, снежный лес для поздних глав |
| Island Pack Lite | https://assetstore.unity.com/packages/3d/environments/island-pack-lite-313881 | Asset Store EULA | 1,5 МБ | запасной: пальмы и плот |
| GanzSe FREE Camping | https://assetstore.unity.com/packages/3d/props/ganzse-free-camping-fantasy-low-poly-props-370804 | Asset Store EULA | 8,6 МБ | запасной лагерь; состав и URP не указаны |
| Simple Stylized Water | https://assetstore.unity.com/packages/vfx/shaders/simple-stylized-water-393128 | Asset Store EULA | 5,9 МБ | вода; URP, Unity 6000.3 |
| One Click Add Water | https://assetstore.unity.com/packages/package/305970 | Asset Store EULA | 18,3 МБ | вода; URP, Unity 6000.0 |
| Human Crafting Animations FREE | https://assetstore.unity.com/packages/3d/animations/human-villager-animations-free-157920 | Asset Store EULA | 9,8 МБ | рыбалка, молоток, сбор |
| KayKit Character Animations | https://kaylousberg.itch.io/kaykit-character-animations | CC0 1.0 | 14 МБ | AUD-61: временно импортирован один FBX Rig Medium Simulation. Три клипа лежания проверены на двух ригах Rocketbox, для кровати не подошли. Перенос остальных клипов не проверен |
| Sea Waves with Tern Calls | https://bigsoundbank.com/sea-waves-and-seagulls-s0267.html | CC0 | OGG 1,6 МБ, 58 с | прибой и птицы |
| radio_static | https://freesound.org/people/jascha23/sounds/161083/ | CC0 | WAV 8,8 МБ, 63 с | шум эфира |
| Slow tune through 40 meters | https://freesound.org/s/243546/ | CC0 | WAV 9,2 МБ, 11 мин | поиск волны; слышны чужие голоса, вырезать |
| Saw | https://bigsoundbank.com/saw-s0016.html | CC0 | OGG 273 КБ, 9 с | пила |

- **Решение по стилю (владелец, 24.12.2026):** эталон — то, что сейчас в игре: дома и природа Willowbrook, люди Rocketbox. Что выбивается, не берём и ищем дальше. Первая рекомендация по моделям отменена.

| Набор | Сверка с кадром Willowbrook по превью | Итог |
|---|---|---|
| Survival Pack, Ultimate Nature | гранёные формы, заливка без текстур; рядом с листвой MegaKit чужие | не берём |
| Pirate Kit | мультяшные пальмы с гладкими листьями, пиратский декор | не берём |
| Kenney Survival Kit | другая палитра и упрощённые кубические формы | не берём |
| Ultimate Modular Ruins | игрушечная плитка подземелья | не берём |
| Island Pack Lite, GanzSe Camping | мультяшный остров; фэнтези-лагерь, вид не подтверждён | не берём |
| Fantasy Props MegaKit [Standard] | та же серия MegaKit, что деревья и город | **импортирован: 41 модель** |
| Medieval Village MegaKit [Standard] | та же серия; камень, лестницы, доски, без красных крыш | **импортирован: 73 модели** |
| Simple Stylized Water | спокойная вода без мультяшного контура | подходит по превью; добавляет владелец |

- **Fantasy Props MegaKit[Standard].zip**, 143 МБ, CC0, 94 модели, https://quaternius.itch.io/fantasy-props-megakit: верстак, столы, бочки, ящики, котёл, верёвки, топор, кирка, подвесной фонарь, навес с тканью, кровать, сундук.
- **Medieval Village MegaKit[Standard].zip**, 153 МБ, CC0, 176 моделей, https://quaternius.itch.io/medieval-village-megakit: каменные стены, арки, двери, лестницы, доски, столбы — для маяка, Зала и плота.
- **Импорт (владелец разрешил 24.12.2026):** материалы — `Assets/_Project/Art/Materials/Survival`. 19 моделей сняты в Unity рядом с домом, деревом и человеком Willowbrook, все 130 просмотрены листом превью: единый стиль PASS. Удалены как средневековые: котёл с узором, кованый сундук, настенный фонарь, факел, кружка, свитки, арочная полка, книга с оковкой, двери с кольцами и решётками, кованый забор.
- **Осталось по материалам:** бутылки и вазы серые — их цвет хранится в вершинах, а URP/Lit его не читает.
- **Пальмы, палатка, рюкзак, костёр, скалы:** варианты — ниже, «Поиск недостающего (SUR-52)». Mobile Palm Pack и Palm Tree Pack Free сняты с продажи.
- **Скачано:** море и пила с BigSoundBank (`Audio/SFX/BigSoundBank`, CC0). Два звука эфира на Freesound требуют входа в аккаунт, их не скачать без владельца.
- Из наборов не брать оружие, скелетов, пиратов и аптечки с красным крестом (это охраняемая эмблема).
- Работа водных шейдеров в Unity 7 не подтверждена. Ассеты Asset Store добавляет в аккаунт владелец.

### Поиск недостающего (SUR-52, 24.12.2026)

Сверка по превью с кадром Willowbrook. **Ничего не скачано**, вид в Unity NOT RUN. Размер моделей Sketchfab — архив glTF. Для скачивания со Sketchfab и из Asset Store нужен вход владельца; CC BY требует указать автора в титрах.

| Нужно | Вариант | Лицензия | Размер | Итог |
|---|---|---|---|---|
| Пальмы | [Stylized palm / coconut tree pack](https://sketchfab.com/3d-models/stylized-palm-coconut-tree-pack-35e96b479cf942ad9407eb01a11ffa3a), W_illness | CC BY | 7,1 МБ, 36 186 граней | **рекомендую**: пять форм, листва того же светлого зелёного; автор советует ослабить нормали |
| Пальмы, запас | [Stylized Palm Tree](https://sketchfab.com/3d-models/stylized-palm-tree-22c3a3d3fb7146cfa22850fa31390e5d), KrazzyElf | CC BY | 2,3 МБ, 376 граней | одна форма, для дальнего плана |
| Палатка, рюкзак | [Demo Stylized Camping Kit](https://assetstore.unity.com/packages/3d/props/demo-stylized-camping-kit-304161), Bublisher | Asset Store EULA | 17,9 МБ; URP, Unity 2022.3 | **рекомендую**: ещё спальник, фляга и спички |
| Рюкзак, запас | [travel time](https://sketchfab.com/3d-models/travel-time-cead797bdcf84abfb1cf91f5113b676a), Lora_o | CC BY | 1,4 МБ, 1 952 грани | рюкзак с ковриком |
| Скалы | [Stylized Rocks Free Demo Pack](https://assetstore.unity.com/packages/3d/environments/landscapes/stylized-rocks-free-demo-pack-355500), 3DMarkus | Asset Store EULA | 150,2 МБ; URP, Unity 6 | **рекомендую**: 2 утёса, 2 группы, 3 камня, LOD и коллайдеры |
| Скалы, запас | [Free Pack - Rocks Stylized](https://assetstore.unity.com/packages/3d/environments/free-pack-rocks-stylized-316250), PolyOne | Asset Store EULA; на Sketchfab CC BY | 8,4 МБ | 11 камней, светлее и проще |
| Фонарь | [Storm Lantern](https://sketchfab.com/3d-models/storm-lantern-painted-oil-lamp-2e87779dfaa74a6d8358efff1561261d), martlabstudio | CC BY | 2,9 МБ, 1 502 грани | **рекомендую** |
| Приёмник Ирис | [Field Radio](https://sketchfab.com/3d-models/field-radio-vintage-stylized-bdc91e0363c140f78afedb0bd1ef4cd6), ian.valeta | CC BY | 11,4 МБ, 20 303 грани | запас: военный вид, а приёмник семейный |
| Костёр | своя сборка | — | — | **рекомендую**: `Pebble_Round_*`, ветки и огонь `CFXR Fire` уже есть |

**Не берём:** Low Poly Coconut Palm Pack и гранёные костры — без текстур; [костёр JDGameDev](https://sketchfab.com/3d-models/campfire-focal-point-2-from-3d-scene-8d020c146a84436e9f2014b68b3c9782) — камни с фототекстурой; самолёты Stormworks — вероятно, выгружены из чужой игры; `SM_Vehicle_Air_Aircraft_Floatplane_01_A` — происхождение неясно; удочка Sea Land — в описании указана некоммерческая лицензия; магнитофоны TEAC и TASCAM — чужая марка и фотореализм; генератор edmund3d — паровая машина; пульт anais.fernandez — космическая станция; камертон The_Vague_Dragon — кубический.

#### Свои модели

Размеры — длина × ширина × высота в метрах, рост героя 1,8. Материалы — `Art/Materials/Survival`, гладкие формы с фасками, без чужих марок. Всё, что выглядит рабочим, работает.

| Предмет | Размер | Из чего и что видно |
|---|---|---|
| Гидросамолёт, `seaplane` | 12 × 17 × 4 | **готов.** Салон на 8 мест, кабина с приборами, внутри можно стоять. Части: `Hull`, `Wing_Left`, `Wing_Right`, `Tail`, `Float_Left`, `Float_Right`. Двигаются: `Door` (105° вокруг `y`), `Cockpit_Door`, `Propeller`, штурвалы `Yoke_*`, `Throttle`, стрелки `Needle_Clock_Hour`, `Needle_Clock_Minute`, `Needle_Compass`, `Needle_Altimeter`; рация `Radio` вынимается |
| Обломки, `seaplane_wreck` | 18 × 16 | **готовы.** Корпус расколот за задней стенкой салона, чтобы Тео было откуда выручать; хвост, оторванное крыло и один поплавок лежат отдельно, пробоины сквозные, одно лобовое стекло выбито. Дверь прижата балкой `Beam` с точками `beam_grip_low`, `beam_grip_high` |
| Пульт станции, `station_console` | 2,4 × 0,9 × 1,34 | **готов.** Скошенная панель `Panel`: ручки `Knob_1`–`Knob_3`, экран с тремя волнами `Wave_1`–`Wave_3` (совпадают при местном `y` = 0), рубильник `Switch_Lever` (0° включён, 75° выключен), стрелка `Gauge_Needle`. Сверху гнездо: камертон ставится в `fork_socket`. Пусто — включить `Bolts_Loose`, занято — `Bolts_Fixed`; ключ `Wrench` лежит на столе |
| Камертон, `station_fork_1`–`station_fork_5` | 0,15 × 0,08 × 0,6 | **готов.** Две ветви и стержень, светлый металл; пять одинаковых, различаются клеймом I–V |
| Магнитофон, `station_tape_recorder` | 0,45 × 0,23 × 0,45 | **готов.** Катушки `Reel_Left`, `Reel_Right` вращаются; остаток плёнки — масштаб `Tape_Left`, `Tape_Right` по `x` и `y` от 0,3 до 1; кончилась — скрыть `Tape_Path`; клавиши `Key_1`–`Key_5`, пятая красная |
| Генератор, `station_generator` | 1,4 × 0,86 × 1,0 (с кабелем) | **готов.** Мотор, бак, выхлоп, маховик `Flywheel` с рукояткой ручного пуска вращается вокруг `x`; кабель: `Cable_Loose` лежит вилкой на полу, `Cable_Plugged` входит в розетку щита, если щит стоит в точке `switchboard_spot` |
| Щит, `station_switchboard` | 0,98 × 0,5 × 1,6 | **готов.** Напольный: розетка сбоку, рубильники `Switch_Lever_1`–`Switch_Lever_3` (0° включён, 75° выключен), над каждым лампа `Lamp_Lit_1`–`Lamp_Lit_3` (показывать, когда включён), три трубы с проводкой в пол |
| Удочка, `camp_fishing_rod` | 1,8 × 0,07 × 0,12 | **готова.** Ветка с кольцами, леска, поплавок, крючок; хват `grip_right`. В покое `Tackle_Stowed`; при ловле `Tackle_Cast`: держать отвесно, длина лески — масштаб `Line` по `y`, `Float` двигать на ту же длину |
| Сборник воды, `camp_water_collector` | 1,55 × 1,55 × 1,4 | **готов.** Четыре кола, ткань воронкой с настоящим отверстием, `Bucket_Wooden_1` под стоком; `Bucket/Water` двигается между `water_level_min` и `water_level_max` |
| Сушилка, `camp_drying_rack` | 1,8 × 0,67 × 1,52 | **готова.** Две стойки, три перекладины; продукты вешаются отдельно в `hang_slot_1`–`hang_slot_9` |
| Мачта приёмника, `camp_receiver_mast` | 2,0 × 2,3 × 5 (с растяжками) | **готова.** Шест из двух жердей, три растяжки на кольях, провод до дощечки с двумя клеммами; дальше провод тянуть от `wire_end` |
| Навес, `camp_lean_to` | 3 × 2,5 × 2,35 | **готов.** Четыре кола и ткань; под ним можно стоять у переднего края, места `shelter_1`, `shelter_2` |
| Плот, `raft` | 4,7 × 3 × 3,5 | **готов.** Пять частей из `STORY_ISLAND` 3.6 отдельными объектами `Part_1_Logs`–`Part_5_Rudder`: брёвна, настил, опора мачты, парус, руль. Парус поворачивается вокруг мачты до 35° в обе стороны, весло `Rudder_Oar` — до 30° |
| Костёр, `camp_fire` | 1,0 × 1,0 × 0,5 | **готов.** Круг камней, пять веток; виды `State_Laid` (включён), `State_Burning` (пламя и свет), `State_Embers` — включать один |

Готовые предметы лежат в `Prefabs/Survival`, собирает их пункт меню `LifeSim/Survival/Build Prefabs` (`Editor/Survival`). Он создаёт только недостающие префабы; чтобы пересобрать один, удалить его и запустить снова. Сетки — `Art/Survival/Meshes`, материалы — `M_Survival_Camp_*` и `M_Survival_Station_*`. Точки стоят под `Anchors`, у каждого есть `approach`. Видами и поворотами управляет игра: код для этого — SUR-10, SUR-11, SUR-12 и SUR-19.

- **Модули.** Готовая система крафта или лагеря не нужна: бесплатной подходящей не найдено, а своё уже есть в `UnityTemplates` — `inventory`, `quests`, `switches` (рычаги, плиты, двери), `handling`, `interactable`, `conditions`, `building-placement`. Подключать по задачам.
- Не прочитаны (403): kenney.nl и opengameart.org.
