# Task 018 — недостающие модели быта (импорт Kenney выполнен, остаток: телефон, часы, касса)

Дата: 08.12.2026. Статус: **частично**. По решению владельца («Да, импортируй») импортирован Kenney Furniture Kit, собраны 6 префабов-обёрток с якорями, шесть привязок переведены в `VERIFIED`. Не закрыты телефон, настенные часы и касса: в Kenney их нет. Блок 018 остаётся в `TASK_LIST.md`.

## Что проверено

Все импортированные FBX-паки с мебелью и бытом (House Interior, Sushi Restaurant Kit, Downtown City MegaKit; Food Pack и Nature для быта не нужны) прошли ручную проверку: 75 кандидатов отрисованы в Play mode отдельной камерой и просмотрены на контактных листах (временный тест удалён; материалы-ошибок нет у всех 75). Это проверка формы и габаритов: рендер без атласа материалов, без поворота под сцену. Масштаб, материалы URP, якоря и навигация NOT RUN.

## Результат по предметам демо (`AssetBindings.csv`, 43 демо-предмета, 7 уже `VERIFIED`)

**Есть подходящая модель в импортированных паках (нужен префаб и привязка):**

| Логический ID | Модель |
|---|---|
| rug_small | `Carpet_1`, `Carpet_2`, `Carpet_Round` (House), `Decoration_Carpet` (Sushi) — толщина 0,02–0,04, ковёр есть |
| stove_basic | `Kitchen_Oven` (уже `VERIFIED`), также `Kitchen_Oven_Large` |
| nightstand | `NightStand_1..3` |
| dresser | `Drawer_1..5` (длинные комоды) |
| bookshelf_basic, shelf_wall, shop_shelf | `Bookshelf`, `Shelf_1/2/Large/Small1..3`, Sushi `Wall_Shelves` |
| counter_basic, sink_kitchen, cafe_counter | `Kitchen_Cabinet1/2/Small`, `Kitchen_*Drawers`, `Kitchen_Sink`; Sushi `Environment_Counter_*` |
| shower_basic, toilet_basic, sink_bath, mirror_basic | `Bathroom_Shower1`, `Bathroom_Toilet`/`Toilet2`, `Bathroom_Sink`, `Bathroom_Mirror1/2` |
| lamp_basic, lamp_floor, lamp_ceiling | `Light_Desk`, `Light_Floor1..4`, `Light_Ceiling1..6`, `Light_Chandelier` |
| curtain, bin, plant_large, painting | `Curtains_Double/Single`, `Trashcan_*`, `Houseplant_1..8`, Sushi `Decoration_Painting(_Small)` |
| bed_comfort, table_coffee, bench_public | `Bed_King`, `Table_RoundSmall2`, Sushi `Environment_Bench` |
| chair_padded, chair_office, armchair_basic | эквиваленты `Chair_2..4`, `Stool`, `Couch_Small2` (одноместный диван); настоящего офисного кресла нет |

**Нет ни в одном импортированном паке (по ручному просмотру, а не по имени):**

| Предмет | Влияние |
|---|---|
| computer_basic / ноутбук / монитор | блокирует демо-действия `work_remote`, `play_game`, `study`, `job_search` (`Actions.csv`, `computer`) |
| tv_basic | досуг у телевизора |
| wardrobe_basic | гардероб: ближайшие `Drawer_*` — низкие комоды, `Bookshelf` — открытые полки |
| phone_basic, book_basic, clock_wall, cash_register | мелкие предметы; `desk_basic` — стол есть (`Environment_Table`, `Table_*`), письменного нет |
| microwave | только `full`-издание, для демо не нужен |

## Варианты бесплатных паков (архивы скачаны вне репозитория и просмотрены поимённо, 08.12.2026)

Оба архива лежат в `C:/Users/RDragon/AppData/Local/Temp/claude/s/981294091918/scratchpad/furn_dl/`; в проект ничего не импортировано.

1. **Kenney — Furniture Kit 2.0** · https://kenney.nl/assets/furniture-kit · CC0 (`License.txt` внутри архива) · `kenney_furniture-kit.zip`, 5 130 729 байт, SHA-256 `e67652d0932cee41683f74711c03d3e192a2af9979ef8e6b237711f5482d46b0` · 140 моделей в FBX, GLB, OBJ, DAE, STL.
   Закрывает пробелы: `computerScreen`, `computerKeyboard`, `computerMouse`, `laptop`, `desk`, `deskCorner`, `chairDesk` (офисное кресло), `televisionModern`, `televisionVintage`, `cabinetTelevision(Doors)`, `kitchenMicrowave`, `books`, `radio`, `rugRectangle/Round/Rounded/Square/Doormat`; гардероб ближайший `bookcaseClosedDoors`/`bookcaseClosedWide` (закрытый шкаф с дверцами, не гардероб в строгом смысле) и `coatRack`. Не закрывает: телефон, настенные часы, кассу.
2. **KayKit — Furniture Bits 1.0 FREE** · https://kaylousberg.itch.io/furniture-bits · CC0 (`License.txt` внутри) · `KayKit_Furniture_Bits_1.0_FREE.zip`, 3 780 559 байт, SHA-256 `e6d75f34c5545486b5a8f45f86209dbd49092f3e77ae23011bdb87edab89e7e4` · 53 модели FBX. Состав: кровати, диваны, кресла, стулья, столы, шкафчики, полки, ковры, рамки, лампы, подушки, книги, кактусы. **Компьютера, ТВ, гардероба нет**: слова «мониторы, компьютеры» на странице относились не к бесплатной части. Годится только как стилевой дубль мебели.
3. **Quaternius Ultimate Furniture / Furniture Pack** (20 и 23 модели, CC0): не скачивались, электроники по описанию нет; вариантом для пробелов не считаются.

Стиль: Kenney — плоские формы с цветными материалами, Quaternius — тоже low-poly, но другая палитра; на сцене с Quaternius-мебелью потребуется единая палитра материалов (проектные варианты в `Assets/_Project/Art`).

**Рекомендация: Kenney Furniture Kit.** Он закрывает компьютер, ТВ, микроволновку, письменный стол и офисное кресло. Импорт по правилам репозитория: `Assets/ThirdPartyAssets/Packs/Kenney Furniture Kit/` (FBX и текстуры, лицензия, `.meta`), строка в `ASSET_REGISTER.csv`, запись в `AssetAudit`. Не закрытыми останутся телефон, часы, касса и настоящий гардероб: для них документируются эквиваленты (`bookcaseClosedDoors` как шкаф) либо исключения.

## Импорт и результат (08.12.2026)

- Импорт: `Assets/ThirdPartyAssets/Packs/Kenney Furniture Kit/` — 140 FBX (`FBX/`) и `License.txt` (CC0); OBJ, DAE, GLB, STL, PNG-превью не импортировались. Архив вне репозитория, SHA-256 `e67652d0…06b0` (полный хеш в `ASSET_REGISTER.csv`). Материалы моделей — URP/Lit, цвета заданы самим FBX; текстур-атласа нет.
- Масштаб: модели Kenney в «сыром» виде вдвое-впятеро крупнее человека (стол 7,3 м), поэтому `globalScale = 0,2` на каждом использованном FBX (после него стол 1,47×0,78×0,77 м, офисное кресло высотой 1,22 м, шкаф 0,8×1,7×0,5 м).
- Инструмент: `LifeSim/Furniture/Build Kenney Furniture Prefabs` (`Assets/_Project/Editor/Furniture/FurniturePrefabBuilder.cs`). Идемпотентен: существующие префабы не перезаписываются (GUID сохраняются), масштаб импорта выставляется только при расхождении.
- Префабы `Assets/_Project/Prefabs/Furniture/`: `computer_basic` (монитор, клавиатура, мышь; якорь `device_access`), `tv_basic` (`look_target`), `desk_basic` (`surface_slot`), `chair_office` (`approach`, `seat_pose`), `wardrobe_basic` (`approach`, `storage_access`; модель `bookcaseClosedDoors`), `book_basic` (без якорей, предмет инвентаря). Структура: корень на полу, `Model` (центр по XZ, низ на y=0), `Anchors/Anchor_<роль>`.
- `AssetBindings.csv`: шесть строк `VERIFIED` с `prefab_guid` и `license_record`; `ASSET_REGISTER.csv`: новая строка Kenney; `AssetAudit_001.md`: запись. Строки-варианты (`*_finish_*`) не менялись, `runtime_gate` оставлен `disabled_until_asset_validation` (как у остальных `VERIFIED`).
- Отступления от списка ролей: у `tv_basic` якорь назван `look_target` (в таблице `look_target_optional`), у `computer_basic` нет `device_access_optional`. Размер компьютера 0,89×0,52 м против 0,6×0,4 из таблицы (монитор Kenney широкий).

## Решения для владельца

- Телефон (`phone_basic`), настенные часы (`clock_wall`) и касса (`cash_register`) в Kenney отсутствуют. Варианты: найти другой бесплатный CC0-пак с мелкой электроникой, принять заглушки (например, `radio` или `laptop` как телефон не годятся по роли), либо оставить `UNVERIFIED` и не открывать связанные действия (`send_message`, `shop`, `work_shift` на кассе) в демо.
- Принять `bookcaseClosedDoors` как гардероб (дверцы закрыты, `change_clothes` визуально не проигрывается).

## Проверки

- PASS — `FurnitureAssetsTests` (14 тестов): лицензия на месте, у каждого префаба есть рендереры, материалы с шейдером (не InternalErrorShader), низ на y=0, размеры <2 м, объявленные якоря существуют, повторная сборка не меняет GUID.
- PASS — EditMode целиком: 371 тест пройден, 0 упавших; консоль без ошибок.
- PASS — валидатор GameData (в составе EditMode) принимает `VERIFIED` строки с GUID и лицензией.
- NOT RUN — визуальная проверка префабов на сцене (цвета, поворот лицом к персонажу), расстановка в доме, взаимодействие через `InteractionPoint`, навигация и коллайдеры (префабы без коллайдеров), анимации работы за компьютером (`work_remote` и др. клипов нет, см. Task 017).

## Следующий шаг

Решить по телефону, часам и кассе, затем закрыть Task 018. Task 019 (бытовые действия, набор 2) зависит от 010, 017, 018.
