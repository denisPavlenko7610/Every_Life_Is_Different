# Каталог анимаций и контракт взаимодействий

v0.4 · Семантические ключи ниже не означают, что клип существует. Факты аудита Task 017 от 08.12.2026 сняты в Unity Editor 7.0.0a23 и приведены отдельно; структурное совпадение путей костей не является визуальной приёмкой.

| Семантический ID | Назначение | Тип | Fallback до проверки |
|---|---|---|---|
| idle | Ожидание | loop | Базовая стойка |
| walk | Перемещение | loop | Нейтральная поза до принятия подходящего locomotion |
| run | Быстрое перемещение | loop | walk, без ложной скорости |
| turn | Поворот | transition | Плавный yaw |
| sit_enter / sit_loop / sit_exit | Стул, диван | enter/loop/exit | Не объявлять готовым без позы |
| sleep_enter / sleep_loop / sleep_exit | Кровать | enter/loop/exit | Логическое действие в debug, не для релиза |
| eat / drink | Еда | loop | Нейтральный визуальный fallback; не подменять жестом руки |
| cook | Кухня | loop | Нейтральный визуальный fallback; не имитировать готовку |
| wash | Гигиена | loop | Нейтральный визуальный fallback; приватность решается отдельно от анимации |
| type / read | Работа и досуг | loop | Нейтральный визуальный fallback до проверки подходящей позы и жеста |
| talk / listen | Разговор | loop | Нейтральные верхние слои |
| wave / handshake | Знакомство | one-shot | wave без физического контакта |
| hug / kiss | Романтика | paired | Отложить, если контакт выглядит плохо |
| happy / sad / angry | Эмоции | one-shot | Иконка эмоции |
| pick_up / put_down / carry | Предметы | transition/loop | Предмет не телепортировать на глазах без решения |
| exercise | Спорт | loop | Действие после демо при наличии клипа |
| phone | Телефон | loop | Нейтральная поза |

## Реестр фактических клипов
Для каждого ключа заполнить: pack, relative clip path/GUID, license record, rig/avatar, duration, loop, root motion, pose offsets, masks, event markers, IK sockets, tested model IDs, status, issues. Не привязывать gameplay к строковому имени Animator state. Маппинг animation semantic ID → проверенный clip через presentation catalog. Если клипа нет, статус MISSING, а не выдуманное имя.

## Task 017 — фактический аудит (08.12.2026)

Editor API прочитал вложенные `AnimationClip`, `ModelImporter` и пути transform-кривых без изменения сцены или ThirdPartyAssets. Совпадение путей подтверждает только структурную адресацию кривых; loop seam, якорные смещения, Runtime Animator playback и визуальная пригодность не проверялись.

В `InteractionPrototype` mesh-пути подтвердили соответствие `Adult_A` модели `Casual_Hoodie.fbx`, а `Adult_B` — `Casual.fbx`; у обоих `Animator` нет Avatar и `RuntimeAnimatorController`. Editor-only `AnimationMode.SampleAnimationClip` с точным встроенным `CharacterArmature|Walk` в четверти длительности изменил углы костей на парных моделях: у `Adult_A` плечи ~1.9°, верхние руки ~27.6–28.1°, предплечья ~28.8–29.1°; у `Adult_B` плечи ~3.2°, верхние руки ~28.1–28.9°, предплечья ~28.8–29.1°. После остановки preview `sceneDirty=false`; Scene View не показал различимую деформацию меша, поэтому визуальная проверка и Play Mode остаются `NOT RUN`. Изменение transform-кривых не является приёмкой визуальной совместимости.

### Риги и библиотеки

- `Assets/ThirdPartyAssets/Characters/Ultimate Modular Men- Feb 2022-20261207T115237Z-1-001/Ultimate Modular Men- Feb 2022/Individual Characters/FBX/Casual_Hoodie.fbx` — `Generic`, `NoAvatar`, 62 bones / 85 transforms; встроенные `CharacterArmature|Idle`, `CharacterArmature|Idle_Neutral`, `CharacterArmature|Walk`, `CharacterArmature|Interact` и `CharacterArmature|Wave`. Примеры: `Idle_Neutral` 1.667 с, 30 fps; `Walk` 1.333 с, 30 fps; `Interact` 1.267 с, 30 fps.
- `Assets/ThirdPartyAssets/Characters/Ultimate Modular Women - April 2022-20261207T115250Z-1-001/Ultimate Modular Women - April 2022/Individual Characters/FBX/Casual.fbx` — `Generic`, `NoAvatar`, 62 bones / 85 transforms; содержит те же названия клипов `Idle`, `Idle_Neutral`, `Walk`, `Interact` и `Wave`. Примеры: `Idle_Neutral` 2.083 с, 24 fps; `Walk` 1.667 с, 24 fps; `Interact` 1.583 с, 24 fps.
- У двух CharacterArmature-моделей по 63 уникальных transform-пути клипа; все эти пути присутствуют на обеих иерархиях (`63/63`). Перечисленные встроенные клипы имеют `loopTime=false`, `hasRootCurves=false`, `hasMotionCurves=false`; использование их как повторяющихся циклов и визуальная поза не проверены.
- `Assets/ThirdPartyAssets/Animations/Universal Animation Library 2[Standard]/Female Mannequin/Unity/Mannequin_F.fbx` — файл существует и импортирован как `Generic/NoAvatar`, 65 bones / 68 transforms. Четыре анимационных FBX — `UAL1_Standard.fbx`, `UAL1_Standard_RM.fbx`, `UAL2_Standard.fbx`, `UAL2_Standard_RM.fbx`; каждый содержит 43 клипа, все 43 клипа каждого файла адресуют пути на `Mannequin_F`. У выбранных UAL-кандидатов 66 transform-путей: они разрешаются на Mannequin, но ни один не совпал с CharacterArmature (`0/66`).
- Проверенные названия UAL-кандидатов: `Armature|Sitting_Idle_Loop` (1.667 с), `Armature|Sitting_Talking_Loop` (2.933 с), `Armature|Sitting_Enter` (1.300 с), `Armature|Sitting_Exit` (1.033 с), `Armature|LayToIdle` (1.533 с). Несмотря на суффиксы `Loop` и `_RM`, у этих импортированных клипов `loopTime=false`, `hasRootCurves=false`, `hasMotionCurves=false`. UAL1/UAL2 лицензированы CC0 1.0 согласно локальным данным `AssetAudit_001.md`.
- `Human Basic Motions` — 121 FBX согласно `AssetAudit_001.md`; пример `HumanF@Idle01` (2.7 с, 30 fps) и `HumanF@Walk01_Forward` (0.8 с, 30 fps) импортированы как `Human`, `CopyFromOther`, без Avatar. У обоих `loopTime=true`, `hasRootCurves=true`, `hasMotionCurves=false`; их Humanoid-кривые не подтверждают применимость к целевым `Generic/NoAvatar` персонажам. В поиске названий бытовых действий для этого пакета подходящие клипы не выявлены.
- Структурный результат по UAL означает соответствие его собственному Mannequin, не успешный ретаргет на персонажей игры. Суффикс `_RM`, имя с `Loop` и одинаковое число костей не считать доказательством root motion, зацикливания или совместимости.

### Семантические ключи Task 017

| Ключ | Найденный кандидат | Статус для игровых персонажей | Данные и fallback |
|---|---|---|---|
| `idle` | Встроенный `CharacterArmature|Idle_Neutral` в двух FBX персонажей | `UNVERIFIED` — пути совпадают, визуальный тест `NOT RUN` | Loop выключен в клипе; до приёмки — нейтральная поза |
| `walk` | Встроенный `CharacterArmature|Walk` в двух FBX персонажей | `UNVERIFIED` — пути совпадают, визуальный тест `NOT RUN` | Loop выключен, root/motion curves отсутствуют; до приёмки — без неподтверждённой walk-анимации |
| `sit` | UAL `Armature|Sitting_Idle_Loop` | `MISSING` для CharacterArmature; структурно подходит только Mannequin | Не использовать вместо проверенной позы; нейтральный fallback |
| `lie` | UAL2 `Armature|LayToIdle` — переход, не loop-поза | `MISSING` для CharacterArmature | Нейтральный fallback |
| `eat` | Подходящий клип не подтверждён | `MISSING` | Нейтральный fallback; не имитировать действие |
| `shower` | Подходящий клип не подтверждён | `MISSING` | Нейтральный fallback; не имитировать действие |
| `type` | Подходящий клип не подтверждён | `MISSING` | Нейтральный fallback; не имитировать действие |
| `cook` | Подходящий клип не подтверждён | `MISSING` | Нейтральный fallback; не имитировать действие |
| `clean` | Подходящий клип не подтверждён | `MISSING` | Нейтральный fallback; не имитировать действие |
| `read` | Подходящий клип не подтверждён | `MISSING` | Нейтральный fallback; не имитировать действие |

### Выбранный источник и другие бесплатные варианты

KayKit выбран владельцем и скачан только для аудита во временную папку вне репозитория; в проект набор не импортирован. Архив `KayKit_Character_Animations_1.1.zip` — 14,858,957 байт; SHA-256 `65882F31F905AD2E953819648A59287CDEAB8F623908D5EF701971D3758BE20F`. ZIP содержит 14 FBX и 14 GLB файлов категорий `Rig_Medium`/`Rig_Large`, два mannequin FBX/GLB и `License.txt`; индивидуальные клип-имена по ZIP-листингу не определены. Прочитанный внутриархивный `License.txt` подтверждает Creative Commons Zero (CC0), бесплатно для личных, учебных и коммерческих проектов; кредит автора необязателен. Страница автора также указывает, что генеративный AI не использовался. Ни один клип всё ещё не подтверждён на ригах проекта.

1. [Motifect Daily Life Motion Pack](https://motifect.itch.io/motifect-daily-life-motion-pack) — 40 humanoid FBX + BVH, ZIP 12 MB; автор заявляет бесплатное использование в личных и коммерческих играх, но отдельная CC/SPDX-лицензия не указана. Содержит сидение, разговорные жесты, поднятие предметов и двери; AI-assisted, требует отдельного решения владельца.
2. [KayKit — Character Animations](https://kaylousberg.itch.io/kaykit-character-animations) — 161 humanoid animation; бесплатная запись загрузки `Free 1.1` размером 14 MB, FBX/GLTF, CC0 1.0. Фактический архив `KayKit_Character_Animations_1.1.zip` (14,858,957 байт) скачан вне репозитория; см. SHA-256 выше. Включает сидение, лежание и общие tool/work действия; рассчитан на KayKit Rig Medium/Large, ретаргет на проектные риги не проверен. Автор указывает, что eating/drinking — будущий контент, не включённый в текущий список.
3. [Adobe Mixamo](https://www.mixamo.com/) — официальная страница указывает тысячи клипов; бесплатно с Adobe ID, размер отдельного FBX и общий размер библиотеки не опубликованы. [FAQ Adobe](https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html) разрешает royalty-free использование в личных/коммерческих проектах, включая игры; библиотека предназначена для humanoid, а совместимость с Generic ригами проекта не проверена. Не распространять исходную библиотеку как отдельный набор.

Первый аудит ограничивался скачиванием. Решение владельца в AUD-61 от 25.12.2026 разрешило импорт и проверку переноса.

## Task 017 — реестр фактических клипов (08.12.2026)

**Обновление 24.12.2026 (D46).** Персонажи — Microsoft Rocketbox; старые модели и `Avatar_Men_Casual`/`Avatar_Women_Casual` удалены. Avatar каждого человека строит `RocketboxRig`, лежит в `Art/Animation/Avatars`; префабы собирает `CharacterPrefabBuilder`. Стойка и походка взяты из Rocketbox отдельно для женщин и мужчин, остальные клипы прежние. В Rocketbox есть ещё 467 клипов (сидение за столом, разговор, газета, телефон): задача AUD-57.

Источник всех клипов — Universal Animation Library 1 и 2 (Quaternius, CC0 1.0, `License.txt` рядом с FBX). Получены Humanoid-ретаргетом: `LifeSim/Animation/Build Household Clips and Avatars` копирует FBX во временную папку, импортирует как Humanoid и сохраняет клипы в `Assets/_Project/Art/Animation/Household/Household_<ключ>.anim`; Avatar целевых моделей — `Avatar_Men_Casual`, `Avatar_Women_Casual` (модели «Humanoid Rig»). Root motion не используется, привязка клипов к ключам задаётся в `CharacterClipPlayer` на персонаже.

| Ключ | Исходный клип | Длина, с | Loop | Статус |
|---|---|---|---|---|
| `idle` / `idle_male` | Rocketbox `f_idle_breathe_01` / `m_idle_breathe_01` (MIT) | 2,67 / 2,73 | да | PASS (кадры, тесты) |
| `walk` / `walk_male` | Rocketbox `f_walk_neutral` / `m_walk_neutral` (MIT) | 1,23 / 1,07 | да | PASS (кадры, тесты) |
| `interact` | UAL1 `Interact` | 2,00 | да | используется действием `take_food`; кадров нет |
| `idle_look` / `idle_shift` / `idle_stretch` | Rocketbox `idle_look_around_01` / `idle_breathe_02` / `idle_stretch_arms_01` (MIT) | 4,5 / 10,0 / 7,3 | нет | PASS (тесты); играют по очереди, если человек стоит 9 с |
| `jog` | Rocketbox `run_slow_01` (MIT) | 0,83 / 0,77 | да | тесты PASS, кадров нет; путь длиннее 14 м |
| `turn_left_90`, `turn_right_90`, `turn_left_180`, `turn_right_180` | Rocketbox, те же имена (MIT) | 1,7–2,4 | нет | PASS (кадры, тесты) |
| `sit_enter`, `sit_enter_left`, `sit_enter_right` | Rocketbox `sit_down_chair_01`, `_right`, `_left` (MIT) | 2,9–4,9 | нет | PASS (диван, стул, кресло; кадры, тесты) |
| `sit_loop` | Rocketbox `sit_chair_idle_neutral_01` (MIT) | 33,2 / 36,1 | да | PASS (кадры, тесты) |
| `sit_exit`, `sit_exit_left`, `sit_exit_right` | Rocketbox `sit_stand_up_chair_01`, `_left`, `_right` (MIT) | 2,5–4,7 | нет | PASS (кадры, тесты) |
| `lie_enter` | UAL2 `LayToIdle`, развёрнутый и запечённый | 1,53 | нет | PASS (кровать) |
| `lie_loop` | UAL2 `LayToIdle`, первый кадр с запечённым движением грудной клетки | 4,00 | да | PASS — дыхание, обе кисти над матрасом на кадрах Willowbrook |
| `lie_exit` | UAL2 `LayToIdle` | 1,53 | нет | PASS (кровать) |
| `eat` / `eat_male` | `sit_loop` + движение рук `HandWorkMotions` (своё, AUD-14) | 8,0 | да | PASS (кадры, тесты) |
| `type` / `type_male` | то же | 8,0 | да | PASS (кадры, тесты) |
| `read` / `read_male` | то же; книга в руках — AUD-43 | 10,0 | да | PASS (кадры, тесты) |
| `cook` / `cook_male` | `idle` + движение рук `HandWorkMotions` | 8,0 | да | PASS (кадры, тесты) |
| `wash` / `wash_male` | то же; руки и посуда | 6,0 | да | PASS (кадры, тесты) |
| `talk` / `talk_male` | Human Basic Motions, `HumanF@Talk01` / `HumanM@Talk01` | 2,3 | да | кадры — PASS, тесты — NOT RUN |
| `listen` / `listen_male` | своё движение (`HandWorkMotions`) | 6,0 | да | кадры — PASS, тесты — NOT RUN |
| `wave` / `wave_male` | своё движение (`HandWorkMotions`) | 3,0 | да | кадры — PASS, тесты — NOT RUN |
| `refuse` / `refuse_male` | своё движение (`HandWorkMotions`) | 2,5 | да | кадры — PASS, тесты — NOT RUN |
| `drink` / `drink_male` | Rocketbox `drink_drinking` (MIT) | 11,9 / 35,0 | да | в наборах, действию не назначен |
| `phone` / `phone_male` | Rocketbox `cell_phone_textmessage` (MIT) | 20,5 / 34,5 | да | в наборах, действию не назначен |
| `talk` / `listen` | UAL1 `Idle_Talking_Loop`, `Sitting_Talking_Loop` | — | — | кандидат, не подключён |
| `pick_up` / `carry` | UAL1 `PickUp_Table`, UAL2 `Walk_Carry_Loop` | — | — | кандидат, не подключён |
| `shower`, `clean` | нет | — | — | MISSING, запасной вариант `idle` |

AUD-61 (28.12.2026): `Rig_Medium_Simulation.fbx` из KayKit Character Animations 1.1 временно импортирован как Humanoid. На двух ригах Rocketbox `Lie_Down` (3,00 с), `Lie_Idle` (2,67 с) и `Lie_StandUp` (2,33 с) дают позу поперёк якоря и переходы, рассчитанные на пол. Использован согласованный запасной вариант с посадкой на край и дыханием. Временный FBX удалён, `lie_enter` и `lie_exit` используются в InteractionPrototype. Положение кистей исправлено в кривых плеч `lie_loop`. Команда `LifeSim/Animation/Rebuild Sleep Clip` пересобирает клип с прежним GUID.

## Root motion (25.12.2026)

- Клипы одного человека лежат в `HouseholdClips_Female.asset` и `HouseholdClips_Male.asset` (`CharacterClipSet`). `RootTrackBaker` при сборке измеряет, сколько клип проходит и поворачивает, и сохраняет это в `RootTrack`.
- `Animator.applyRootMotion` выключен: корнем двигает код по записанной кривой. Так шаг совпадает с ногами, а конечная точка всегда точно на якоре мебели или на месте подхода.
- Ходьбу ведёт `NavMeshAgent`: шаг 1,5 м/с, бег 3 м/с (`GaitRules`), скорость клипа подстраивается под скорость тела. Поворот больше 50° человек делает на месте до первого шага.
- `PoseMotion` — порядок у мебели: повернуться, сесть (`SeatRules` выбирает сторону), лечь; при отмене или завершении — те же шаги обратно. Прыжков корня нет.
- `RootTrackBaker` хранит весь путь корня, рабочую часть клипа и моменты, когда стопы стоят на полу. Перемерить без пересборки: `LifeSim/Animation/Measure Clip Movement`.
- `sit_enter_left` значит «подошёл слева от сиденья». В Rocketbox сторона названа по направлению поворота, поэтому имена файлов противоположны.
- Сидячие FBX импортируются с описанием скелета из `idle_breathe_01`: их первый кадр сидячий, и без этого ноги выпрямляются.

## Контакт с полом и мебелью (29.12.2026)

- `FootPlanter` держит опорную стопу на месте, пока клип её не поднял. Если тело ушло дальше 9 см или повернулось больше 28°, человек переступает, по одной ноге. Ноги гнёт `LegSolver` (двухкостный IK, без нового пакета). Правило для каждого шага позы задаёт `PoseMotion.Feet`.
- На времени быстрее ×3 и вне кадра стопы не закрепляются.
- К стулу подходят сбоку: человек отодвигает его (`SeatSlide`), встаёт перед ним, садится и придвигается. Двигается только видимая модель; коллайдер и NavMesh остаются на месте. Если сзади меньше 33 см, работает посадка сбоку.
- Поворот на месте не быстрее 110°/с в среднем (`GaitRules.TurnSeconds`), поворот в пути сглаживает `CharacterMover`.
- Модель должна иметь человеческую высоту: сиденье 0,43–0,49 м, обеденный стол 0,74 м. `PoseHeight` ≈ высота сиденья минус 0,46 м.

## Работа руками (AUD-14, 27.12.2026)

- Готовых клипов не хватило: Rocketbox `work_table` и `work_mid` — работа стоя у станка, `newspaper` — газета под мышкой, UAL2 `Consume` — глоток в боевой стойке. Поэтому движения рук свои: `HandWorkMotions` задаёт цели кистей, наклон и взгляд, `HandWorkBaker` двухкостным IK накладывает их на `sit_loop` или `idle` и запекает обычный Humanoid-клип.
- Высоты целей взяты от мебели дома: столешница 0,78 м, стол с клавиатурой 0,79 м, обеденный стол 0,74 м. Новую высоту сначала добавить в тест `HandsWorkAboveTheSurfaceAndNeverGoThroughIt`.
- Пересборка после правки движений: меню `LifeSim/Animation/Rebuild Hand Work Clips`; GUID клипов сохраняются. Обычная сборка готовые клипы не трогает.
- `eat`, `type` и `read` — сидячие позы (`SeatRules.IsSeated`): человек садится и встаёт теми же `sit_enter`/`sit_exit`. Новую сидячую позу добавить в этот список, иначе человек встанет на сиденье.
- `cook` и `wash`: человек подходит к столешнице ещё на 18 см (`PoseMotion.WorkStep`) и потом отходит.

## Исполнение
Domain action управляет временем и commit; Animator не является единственным источником завершения/награды. Для locomotion сначала in-place + NavMesh; root motion только при согласованной стратегии. Interaction anchor задаёт точную позицию/ориентацию. Руки и предметы — sockets, IK после проверки rig. При отмене гарантирован выход из позы и освобождение слота. Для двух персонажей paired action резервирует оба места и согласие; отсутствие одного участника корректно завершает/отменяет действие. На высокой скорости допустимо сократить визуальные переходы, не менять результат симуляции.

## Приёмка
Проверить клип на обоих базовых rig, loop seam, положение ног/рук, вход/выход, cancel в каждой фазе, ×1/×10, смену одежды и save/load. Отчёт по каждому ключу: PASS/FAIL/NOT RUN, скрин/видео при наличии. Для публичного демо нельзя оставлять обязательное действие с грубым debug fallback.
