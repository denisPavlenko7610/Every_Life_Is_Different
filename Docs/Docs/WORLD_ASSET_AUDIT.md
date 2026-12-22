# LD-001 · Карта мира и аудит ассетов

10.12.2026 · Документация и локальная инвентаризация проверены. Владелец принял 77 привязок VERIFIED без повторной проверки ассетов. Новые размеры и стыки можно замерить при сборке уровня.

## Решение по карте

Demo длится 7 игровых суток и использует полную сцену Willowbrook: 12 жилых участков, 14 жилищ и 5 общественных участков. В Full та же сцена сохраняет CityId и layoutVersion. New Game в Full предлагает минимум два города, включая Willowbrook и Cedar Hills. Новая игра загружает один город. Перенос Demo → Full сохраняет город, ссылки на участки и жилища, состояние и население. Прототипы и Proof of fun могут использовать небольшой фрагмент карты.

В GDD §3 и §13, Functional Spec F04–F06, F21 и F54, документах Demo, редакций, сцен, генерации и переноса обновлён пространственный контракт. В мастер-списке 033 и 068 уточнены как промежуточные срезы, 077 сверяет полную общую сцену по LD-017, 100 использует LD-018 для второго города. Решение [LEVEL_DESIGN §1.1](LEVEL_DESIGN.md#11-новое-решение-об-объёме) сохраняет авторскую геометрию и процедурное заселение из D04.

## Что уже есть в проекте

| Область | Фактический путь и состояние |
|---|---|
| Editor и пакеты | `ProjectSettings/ProjectVersion.txt`: Unity 7 `7000.0.0a23`. `Packages/manifest.json`: URP 17.7.0, AI Navigation 2.0.17, Input System 7.0.0, Localization 2.0.0, VContainer 1.19.0, Pipeline 1.0.1. |
| Сцены | `Assets/_Project/Scenes/MainMenu.unity` и `Prototypes/InteractionPrototype.unity` включены в `ProjectSettings/EditorBuildSettings.asset`. `Prototypes/VisualPrototype.unity` служит арт-срезом. Willowbrook, Cedar Hills и отдельный городской manifest ещё не созданы. |
| New Game и UI | `Runtime/Presentation/UI/MainMenu/MainMenuBootstrap.cs` через `Runtime/Presentation/SceneFlow/SceneNavigator.cs` открывает InteractionPrototype. Ввод прототипа использует `Runtime/Presentation/Input/WorldPointerInput.cs`, блокировку указателя UI Toolkit и `Assets/InputSystem_Actions.inputactions`. Меню и HUD читают `Application/Text/TextService.cs`; источник Unity-таблиц — `Infrastructure/Localization/UnityStringTableReader.cs`. Выбора города нет. |
| Камера, навигация и взаимодействия | `Runtime/Presentation/Cameras/PrototypeCameraController.cs` и `PrototypeCameraRules.cs` дают перспективные orbit, pan и zoom (D41). `Presentation/Navigation/CharacterMover.cs` использует данные `Scenes/Prototypes/InteractionPrototype_NavMesh.asset`. `Presentation/Interaction/InteractionPoint.cs` связывает цели сцены с действиями, `Gameplay/World/WorldObjectRegistry.cs` хранит экземпляры и слоты. |
| Данные и инструменты | `Content/Definitions/GameDataDefinitions.asset`, `Runtime/Infrastructure/Content/GameDataDefinitionLoader.cs`, `Editor/Content/GameData/GameDataDefinitionImporter.cs` и `GameDataValidator.cs`; существующие билдеры в `Editor/{Furniture,Characters,Animation}`. Prefab wrappers в `Prefabs/{Furniture,Characters}`. `Editor/Build/Prototypes/VisualPrototypeConfig.asset` хранит ссылки арт-среза. |
| Переиспользование | В `UnityTemplates.txt` присутствуют `Modules/Core/SceneFlow`, `Modules/AI/NavMeshMovement`, `Modules/Framework/Localization` и `Modules/Presentation/Menus`; в рабочем прототипе проверены пути локальных адаптеров выше. Владение сессией у `Runtime/Application/Session/GameSession.cs`, сборка зависимостей у `Runtime/Bootstrap/InteractionPrototypeScope.cs`. |

Пути `Runtime/`, `Editor/`, `Content/`, `Scenes/` и `Prefabs/` в таблице относятся к `Assets/_Project/`.

## Кандидаты на городские модули

Корни путей относительно `Assets/ThirdPartyAssets/Packs/`. Редакции и лицензии сверены по `ASSET_REGISTER.csv`, локальным файлам и [AssetAudit_001 §2–4, §7–8](AssetAudit_001.md). Размеры с пометкой «предыдущий замер» взяты из §3 этого аудита; размер из названия FBX указан как номинал.

| Корень | Редакция и лицензия |
|---|---|
| `Downtown City MegaKit[Standard]/Exports/FBX (Unity)/` | Бесплатная Standard, CC0 1.0, `License_Standard.txt` в корне пака |
| `Stylized Nature MegaKit[Standard]/FBX (Unity)/` | Бесплатная Standard, CC0 1.0, `License_Standard.txt` в корне пака |
| `Sushi Restaurant Kit - May 2023/Environment/FBX/` | Бесплатный полный пак, CC0 по странице автора, местный `License.txt` и примечание в аудите §8 |
| `Ultimate House Interior Pack - June 2020-20261207T115214Z-1-001/Ultimate House Interior Pack - June 2020/FBX/` | Бесплатный полный пак, CC0 1.0, `License.txt` рядом с `FBX/` |

| Ресурс | Локальный файл | Размер и применение |
|---|---|---|
| Стены, дверь и окно кафе | Sushi: `Wall_Normal.fbx`, `Wall_Door.fbx`, `Wall_Shoji.fbx` | Арт-срез использует коэффициент 0,5. Отдельные bounds и чистые проёмы NOT RUN. Модели подходят для проверки кафе с `Assets/_Project/Art/Materials/M_Sushi_Atlas.mat`. |
| Фасад, окно, дверная коробка | Downtown: `Brick_Window_Square_Single.fbx`, `DoorFrame_Wooden.fbx`, `Trim_FirstFloor_Window_001.fbx` | Предыдущий замер семейства: шаг около 2 × 3 м, ширина фасадных элементов 2,0–2,3 м, толщина 0,2–0,5 м. У бесплатной редакции отсутствует проверенный fake-interior окна. Размер чистого дверного проёма NOT RUN. |
| Кровля | Downtown: `Roof_2x2.fbx`, `Roof_4x4.fbx`, `Roof_Slate_Center.fbx`, `Roof_Slate_Corner.fbx` | Номинал первых двух 2 × 2 и 4 × 4. Фактический шаг, углы и стыки NOT RUN. Кандидаты на отдельную группу рендеринга кровли. |
| Дверь жилья | House Interior: `Door_1.fbx` | Предыдущий замер: высота 4,19 м на исходном масштабе, около 2,10 м при 0,5. Ширину и ось вращения нужно проверить на wrapper. |
| Дорога и тротуар | Downtown: `Street_Asphalt_6x6.fbx`, `Sidewalk_Straight_3m.fbx` | Номинал 6 × 6 м и сегмент 3 м. По плану нужен коридор 7 + 2,5 + 2,5 м, поэтому стыки, перекрёсток и ширина требуют отдельного пробного блока. Для грейбокса достаточно простых проектных плоскостей с нужными размерами. |
| Газон, трава и деревья | Nature: `Grass_Common_Short.fbx`, `CommonTree_1.fbx`, `Bush_Common_Flowers.fbx` | Предыдущий аудит подтвердил работу семейства растительности с масштабом 1. Точные bounds трёх моделей NOT RUN. Для газона подходит простая проектная поверхность, пучки травы — акценты. Для листвы и цветов уже есть `M_Leaves_NormalTree_Cutout.mat` и `M_Flowers_Cutout.mat`. |
| Жилая мебель и кухня | House Interior: `Bed_King.fbx`, `NightStand_1.fbx`, `Kitchen_Fridge.fbx` | Предыдущий замер: кровать 3,06 × 3,95 × 1,21 м, основание около 1,53 × 1,98 м при 0,5. Холодильник высотой 3,31 м, около 1,66 м при 0,5. Bounds тумбы NOT RUN. |
| Мебель общественных мест | `Assets/_Project/Prefabs/Furniture/{bench_public,cafe_counter,shop_shelf,cash_register}.prefab` | Префабы и метаданные есть. Источники и лицензии по точным ключам `Items:bench_public`, `Items:cafe_counter`, `Items:shop_shelf`, `Items:cash_register` в AssetBindings. Размеры и доступ к слотам в публичной сцене NOT RUN. |
| Бытовая анимация | `Assets/_Project/Art/Animation/Household/Household_{idle,walk,interact,sit_enter,sit_loop,sit_exit,lie_enter,lie_loop,lie_exit}.anim` | В репозитории есть ретаргетированные Humanoid-клипы из Universal Animation Library 1 и 2, бесплатная Standard CC0 1.0. Лицензии в `Assets/ThirdPartyAssets/Animations/Universal Animation Library[Standard]/License.txt` и соответствующей папке `Universal Animation Library 2[Standard]`. Подгонка поз к новым объектам и масштаб персонажа в городской сцене NOT RUN. |

URP уже используется арт-срезом. Предыдущий аудит подтвердил загрузку моделей и проверил шейдеры импортированных материалов. Проектные варианты материалов используют URP/Lit. Для Willowbrook нужно проверить сопряжение фасада, двери и крыши в собранном блоке, а также прозрачность растительности и согласованность текстур Downtown с плоскими цветами интерьеров. Если импортированные элементы не дают нужный шаг, первый вариант — проектные стены 1/2/4 м, крыши и бордюры из простых мешей с общей палитрой. Резервные бесплатные варианты улиц и зданий перечислены в [ART_ASSETS §4](ART_ASSETS.md#4-p2--резерв-не-импортировать-всё-сразу).

## GameData

| Каталог | Проверенный результат |
|---|---|
| Housing.csv | 90 строк `candidate_unverified`. `studio_basic` есть в исходном каталоге, но загрузчик прототипа не материализует Housing. Перед назначением жилью типа надо подтвердить размер, число спальных мест и требуемую мебель. |
| Items.csv | 526 строк: 404 `candidate_unverified`, 122 `material_variant_unverified`. Загрузчик читает определения Items, физическое размещение и готовность привязки проверяются отдельно. |
| Actions.csv | 256 строк: 5 `implemented`, 73 `existing_definition_unverified`, 178 `candidate_unverified`. `sleep`, `sit`, `take_food`, `prepare_food`, `eat` найдены и в сериализованном Definitions asset. Доступность зависит от редакции, обработчика и текущих условий. |
| AssetBindings.csv | 916 строк: 77 `VERIFIED` (41 Items, 21 Food, 15 Clothing), 839 `UNVERIFIED`. Все 64 явных пути из VERIFIED существуют и совпадают с GUID в .meta. У остальных 13 путь отсутствует: 6 GUID разрешаются в проектные ассеты, 7 в FBX House Interior (`bed_basic`, `chair_basic`, `sofa_basic`, `table_basic`, `fridge_basic`, `stove_basic`, `plant_basic`). Владелец принял все 77 VERIFIED как проверенные. У них снята метка `disabled_until_asset_validation` в `runtime_gate`. У 839 UNVERIFIED исходные метки сохранены. Загрузчик и валидатор не используют это поле для активации действий. |

## Проверка и продолжение

- PASS — сверка контрактов Demo/Full, 17 прямоугольников участков без пересечений друг с другом и дорожными коридорами, существование выбранных моделей, 77 GUID и точечное изменение CSV.
- NOT RUN — актуальные отдельные размеры, стыковка крыши, тротуара и дверей, визуальная проверка URP и Unity-тесты. Открытый Editor идентифицирован по проекту, но `unity status --project-path . --format json` не вернул ответ при повторной проверке. Размеры, стыки и внешний вид проверяются при сборке грейбокса и пробной библиотеки модулей. Сцену города и время маршрутов проверять в LD-003.
- Следующая задача LD-002. Ей предшествует завершение обязательного A07/T22 TASK-000: слот остаётся занят до безопасного выхода из позы, в том числе при паузе.
- Прочитаны `Docs/README.md`, `DOCUMENT_INDEX`, `LEVEL_DESIGN`, `LEVEL_DESIGN_TASKS`, TASK-000, `ARCHITECTURE`, `DECISIONS`, `PROJECT_STATUS`, `IMPLEMENTATION_STATUS`, `CONTENT_PIPELINE §1, §7`, `GDD §2–4, §13`, `FUNCTIONAL_SPEC F04–F07, F21, F54, §13–14`, `ART_ASSETS §1–6`, `AssetAudit_001 §2–8`, документы `SCENES_PREFABS`, `GAME_EDITIONS`, `DEMO_DESIGN`, `DEMO_SAVE_TRANSFER`, `WORLD_GENERATION §1–3` и `ROADMAP`.
