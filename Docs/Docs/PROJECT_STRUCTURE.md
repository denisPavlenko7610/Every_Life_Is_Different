# Структура Unity-проекта
v0.4 · предлагаемый стандарт для LifeSim; уточняет ARCHITECTURE.md. Применять постепенно, только в scope текущей задачи. Существующие совместимые соглашения сохранять. Раздел 0 описывает фактическое дерево на 10.12.2026; разделы 1–6 — целевой ориентир, где он отличается, действует раздел 0.

## 0. Фактическая структура
Корень игры — `Assets/_Project`; сторонние ресурсы — `Assets/ThirdPartyAssets`. Слой — это сборка; фича — папка внутри слоя. Гибридных сборок по фичам нет (D30).
```
Assets/_Project/
  Runtime/
    Gameplay/          LifeSim.Gameplay       чистые правила, noEngineReferences, зависимостей нет
      Actions/           ActionService (+ ActionChecks, ActionSnapshots), ActionExecution, ActionQueueService,
                         SlotReservations, FoodActionHandler, SocialActionHandler (+ Social* части)
        Effects/         ActionEffectParser, ActionEffectRun, ActionEffectLedger
      AI/                NpcUtilityPlanner, NpcRandomStreams, utility decision snapshots
      Characters/        Character, CharacterState, CharacterRegistry
      Content/           неизменяемые определения и GameDataCatalog
      Economy/           Ledger, Money, EconomyRules
      Housing/           сетка размещения мебели
      Kitchen/           KitchenService, Pantry, FoodStock, CookingRun
      Needs/             NeedsState, NeedsRules
      Simulation/        WorldPosition, TravelRoute, SimulationStepper; Clock/ — GameClock, FixedTickAccumulator
      World/             WorldObject, WorldObjectRegistry (экземпляры, доступ и слоты), CityDefinition и LotDefinition
    Application/       LifeSim.Application    noEngineReferences; → Gameplay
      Simulation/        SimulationRunner, GameClockDriver
      Session/           GameSession, GameSessionSnapshot, SaveMetadata
      Text/              TextService и контракты текста
    Infrastructure/    LifeSim.Infrastructure → Application, Gameplay, Unity Localization
      Content/           GameDataDefinitionLoader, CityLayoutAsset (manifest города)
      Localization/      чтение Unity String Table
      Persistence/       SaveSlotStore, LifeSlots, SaveVersions, SaveFileSystem, SaveMigrationRunner
    Presentation/      LifeSim.Presentation   → Application, Gameplay, RD.DependencyInjection, Input System
      Characters/       CharacterView, CharacterViewFactory
      Navigation/       CharacterMover, NavMeshTravelRouteProvider, PersonTraffic, TrafficRules
      Animation/ Cameras/ Input/ Interaction/ UI/{Common,HUD,Interaction,MainMenu,Saves}
    Bootstrap/         LifeSim.Bootstrap      → все runtime-слои, RD.DependencyInjection; composition root и SimulationTicker
  Editor/              LifeSim.Editor         только Editor; Content/, Build/, Interaction/, Prototype/, World/ (blueprint, validate, preview, export)
  Tests/EditMode/      LifeSim.EditModeTests
  Tests/PlayMode/      LifeSim.PlayModeTests
```
Отличия от целевого дерева ниже: `Assets/_Project` вместо `Assets/LifeSim`, `Assets/ThirdPartyAssets` вместо `ThirdParty`, `Gameplay` вместо `Domain`, имена тестовых сборок `LifeSim.EditModeTests`/`PlayModeTests`, нет `Application/Actions` и `Edition`; сессия находится в `Application/Session`.

Куда класть будущий код: правило или состояние — в `Gameplay/<Фича>`; сценарий, который читает несколько фич или время, — в `Application`; чтение файлов и каталогов, Unity Localization — в `Infrastructure`; MonoBehaviour, UI Toolkit, навигация, анимация — в `Presentation/<Фича>`; связывание реализаций и сцен — только в `Bootstrap`. Примеры: сон — [ACTION_SYSTEM §6.1](ACTION_SYSTEM.md); покупка и потребление еды — §6.2; социальное действие — §6.3 (проектное расширение).

## 1. Корень репозитория
```
LifeSim/
  AGENTS.md
  README.md
  CHANGELOG.md
  .gitignore
  .gitattributes
  .editorconfig
  Assets/
    LifeSim/
      Runtime/
        Gameplay/
          Time/
          Characters/
          Actions/
          Social/
          Economy/
          World/
        Application/
          Actions/
          Simulation/
          Sessions/
          Edition/
        Presentation/
          Camera/
          Characters/
          Interaction/
          UI/
          Audio/
        Infrastructure/
          Persistence/
          Content/
          Platform/
        Bootstrap/
      Content/
        Definitions/
        Catalogs/
        Localization/
        Balance/
        Editions/
      Art/
        Characters/
        Environment/
        Props/
        Materials/
        Animation/
        Audio/
        VFX/
      UI/
        Common/
        Screens/
        Themes/
        Icons/
        Fonts/
      Scenes/
        Bootstrap/
        Menu/
        World/
        Prototypes/
      Settings/
        Rendering/
        Input/
        BuildProfiles/
      Editor/
        Build/
        Validation/
        Import/
        Debug/
      Tests/
        EditMode/
        PlayMode/
        Fixtures/
    ThirdParty/
      Quaternius/
      OtherAuthor/
  Packages/
    manifest.json
    packages-lock.json
  ProjectSettings/
  Docs/
  Tasks/
  Tools/                # скрипты вне Unity, если реально понадобятся
  Builds/               # локальные результаты, не в Git
```
Дерево — целевое, не создавать десятки пустых папок и asmdef. Prototype из Task001 может оставаться по существующему пути; перенос — отдельное согласованное действие Unity Editor с сохранением meta/GUID. Не перемещать сторонние пакеты, требующие собственных путей, без проверки. UPM dependencies остаются в Packages, не копировать PackageCache.

## 2. Границы сборок
Начать с небольшого числа asmdef после появления соответствующего кода. Имена и направления зависимостей (A → B означает A использует B):
```
LifeSim.Gameplay                   (noEngineReferences, зависимостей нет)
LifeSim.Application  → Gameplay (noEngineReferences)
LifeSim.Infrastructure → Application, Gameplay
LifeSim.Presentation → Application, Gameplay
LifeSim.Bootstrap → Application, Infrastructure, Presentation, Gameplay
LifeSim.Editor → необходимые runtime assemblies (Editor only)
LifeSim.EditModeTests → проверяемые assemblies (test only)
LifeSim.PlayModeTests → проверяемые assemblies (test only)
```
Gameplay и Application не ссылаются на UnityEngine, UI, Steam, IO, конкретный DI. Application не импортирует конкретные Unity adapters. Unity-специфические каталоги и persistence находятся в Infrastructure; Composition Root — единственная точка связывания реализации с контрактами. Presentation не пишет напрямую в состояние мира. Не допускать cycles. asmdef для каждой профессии или каждого класса не нужен. Группировка по feature внутри слоя, например Gameplay/Social/Relationships, а не общие каталоги Managers/Helpers/Models с сотнями несвязанных файлов. Отделять assembly только ради реальной границы зависимости/тестирования.

## 3. Где хранить конкретные файлы
| Файл/тип | Путь (пример, не утверждение о существовании) |
|---|---|
| RelationshipState.cs, RelationshipRules.cs | Runtime/Gameplay/Social/Relationships/ |
| RecommendCandidateUseCase.cs | Runtime/Application/Simulation/Employment/ |
| CharacterView.cs | Runtime/Presentation/Characters/ |
| TravelRoute.cs | Runtime/Gameplay/Simulation/ |
| NavMeshTravelRouteProvider.cs | Runtime/Presentation/Navigation/ |
| ActionDefinitionAsset.cs | Runtime/Infrastructure/Content/ |
| Bed definition .asset | Content/Definitions/Items/ |
| Bed.prefab (игровой wrapper) | Art/Props/Furniture/ |
| Original FBX | ThirdParty/Quaternius/<Pack>/ |
| RelationshipPanel.uxml, .uss | UI/Screens/Relationships/ |
| RelationshipPresenter.cs | Runtime/Presentation/UI/Relationships/ |
| JsonSaveStore.cs | Runtime/Infrastructure/Persistence/ |
| SteamPlatformService.cs | Runtime/Infrastructure/Platform/Steam/ |
| Build tool | Editor/Build/ |
| Test fixture for old save | Tests/Fixtures/Saves/ (только синтетические данные) |

## 4. Конфигурация и зависимости
Definitions — авторские неизменяемые значения; runtime state — обычные C# objects; DTO — формат хранения. Asset references разрешаются через типизированный каталог, игровой ID не равен имени prefab или пути. Не использовать Resources как общий каталог и не искать объекты каждый tick. На старте прямые ссылки; Addressables только при измеренной необходимости или разделении контента. Не добавлять DI/R3, если не установлены/не согласованы. Один composition root, одна world session; при выходе полностью освобождаем её подписки, очереди и async operations. Не создавать новый синглтон на каждую систему.

## 5. Правила организации
Имя C# файла соответствует основному типу, namespace LifeSim.<Layer>.<Feature>. Для vendor code оставить оригинальные namespace. Prefab assets именовать по смыслу, например Bed_Single_01, не по произвольному номеру каталога. Суффиксы View, Presenter, Definition, State, System, Store — по обязанности, не декоративно. Runtime не импортирует UnityEditor. Editor и Tests никогда не участвуют в production build. Не складывать пользовательские saves, build logs, ZIP исходников, временные скриншоты в Assets. Git хранит .meta вместе с ресурсом. Переименование папки делать через AssetDatabase или перемещение файла вместе с meta при закрытом редакторе; проверять ссылки.

## 6. Проверка
- Нет циклов asmdef, Gameplay tests выполняются без сцены при соответствующем этапе.
- Удаление Presentation из headless runner не ломает экономику/отношения.
- Два мира можно создать и закрыть последовательно без глобального state leak.
- Demo и Full используют одну структуру, без копий Runtime, UI и World.
- После переноса prefab/scene GUID сохранился; нет Missing Script/потери ссылок.
- Не выполнять масштабную реорганизацию в Task001; сначала inventory и план, затем отдельное разрешение.
