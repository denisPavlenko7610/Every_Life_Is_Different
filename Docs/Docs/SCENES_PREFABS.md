# Сцены, префабы и жизненный цикл мира
v0.4 · целевой production-план после визуального прототипа.

## Сцены
| Scene (предлагаемое имя) | Ответственность |
|---|---|
| Bootstrap | Один composition root, settings, edition, platform, transition; без игровых NPC |
| MainMenu | New Life / Continue / Settings / Quit, импорт demo save в Full |
| Willowbrook | Общая сцена Demo и Full с улицами, жилищами, публичными местами и авторскими точками |
| Cedar Hills | Второй авторский город Full, выбираемый при New Game |
| Survival_* | Зоны кампании «Выживание» (остров, джунгли, лес, солончак, перевал, кальдера); загружена одна, создаются задачами SUR |
| VisualPrototype | Изолированный арт-тест, не включать в Steam build |
| Test_* | Только тестовый контент, не shipping scenes |
Для активного города загружается одна городская сцена. Выбор города выполняется при создании мира. Позже bootstrap persistent (additive или DontDestroyOnLoad для ограниченного root, не оба способа без причины); Menu ↔ World через один SceneFlow. Дома и кафе видимы в одном пространстве; техническое additive-разбиение района допустимо после замеров, не означает отдельные профессии или loading screen.

`Assets/_Project/Scenes/Willowbrook.unity` содержит graybox из манифеста v1 и запечённый NavMesh. Просмотр доступен через прямое открытие сцены. [Отчёт LD-003](../Archive/TaskLD-003_Report.md).

В PlayMode Willowbrook открывает одну городскую сессию. Карта и визиты работают в этой сцене с той же камерой, HUD и очередью действий. [Отчёт LD-005](../Archive/TaskLD-005_Report.md).

## Жизненный цикл
Boot → read edition/config → settings → Menu → create/load validated state → load world scene → bind IDs to views → start ticks → pause/save → unload views/session → Menu. При загрузке не запускать AI до завершения bind. Если map или save невалидны, вернуться в безопасное состояние, не заменяя прежний save. Game clock не зависит от сцены, ownership у session. OnDisable персонажа не уничтожает доменные данные. После возврата в меню уничтожаются session subscriptions, pending paths, async tasks, reservation adapters; не остаются два активных tick runner.

## Иерархия городской сцены
```
Willowbrook
  Environment
    Buildings
    Roads
    Vegetation
  Locations
    Apartment_01
      Geometry
      InteractionSlots
    Cafe_01
  Navigation
  Lighting
  SpawnAnchors
  WorldPresentation
    Characters
    DynamicItems
  CameraRig
  UI
```
Не превращать hierarchy в database отношений, денег и вакансий. Runtime spawn root — визуальные объекты, не постоянные сущности. Stable location/anchor IDs хранятся в authored definitions/scene binding; проверять uniqueness. Не использовать GetInstanceID или scene object name как save ID. Map origin/coordinates, floor/room IDs, world units документировать после greybox. Не помещать вручную случайных NPC в production scene: создаёт generator/session. Для теста допускаются явно маркированные fixtures.

## Prefab ownership
Vendor FBX/материалы сохраняются. Project-owned wrapper: visual child (ссылка на vendor prefab/model), collider, selectable target, interaction anchors, definition binding. Пример кровати: root scale 1, visual child адаптирует пропорции, slots входа и позы сна, collider и navigation obstacle по необходимости. Prefab variants только для реального повторного использования, избегать глубокой цепочки наследования. Runtime меняет instance, не prefab asset. Character prefab: root navigation/view, visual rig, animator adapter, IK anchors, selection; personality/needs/relationships живут в state. Не добавлять Animator на каждый мелкий объект без нужды.

Прототипные wrapper-префабы в `Assets/_Project/Prefabs/Characters/` содержат `CharacterView`, `CharacterMover`, `NavMeshAgent`, `CapsuleCollider` и отдельный visual child. Управление выбором хранится в `GameSession.TryControl`; production roster, кликовый selector, animator adapter и IK anchors этим wrapper-ом не заявляются.

## Навигация, камера, скрытие стен
Геометрия доступности и renderer visibility раздельны: скрытая стена остаётся препятствием. Выбранный этаж влияет на видимость, raycast filter и selection, но не останавливает жизнь NPC. Runtime перемещение мебели валидирует проходы и доступ к slots; стратегия rebake/carving проверяется на реальном AI Navigation. Одновременно используемый предмет нельзя перенести до безопасной отмены. В первом городе начать с плоской доступной геометрии и ограниченного числа этажей. Камера, UI, input независимы от game clock, работают при паузе.

## Приёмка
New life → menu → load → menu 10 раз: одна активная камера/clock/root, нет duplicate subscriptions; save/load не создаёт duplicate NPC, сцены без missing references; переключение видимости не ломает navigation; production scene list не содержит prototype/test. Проверки выполнять только после реализации соответствующего этапа, не в 001.
