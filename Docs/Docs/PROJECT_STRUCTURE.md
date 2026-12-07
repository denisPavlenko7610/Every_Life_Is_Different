# Структура Unity-проекта
v0.4 · предлагаемый стандарт для LifeSim; уточняет ARCHITECTURE.md. Применять постепенно, только в scope текущей задачи. Существующие совместимые соглашения сохранять.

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
        Domain/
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
LifeSim.Domain                     (noEngineReferences при реальной возможности)
LifeSim.Application  → Domain
LifeSim.Infrastructure → Application, Domain
LifeSim.Presentation → Application, Domain
LifeSim.Bootstrap → Application, Infrastructure, Presentation, Domain
LifeSim.Editor → необходимые runtime assemblies (Editor only)
LifeSim.Tests.EditMode → проверяемые assemblies (test only)
LifeSim.Tests.PlayMode → проверяемые assemblies (test only)
```
Domain не ссылается на UnityEngine, UI, Steam, IO, конкретный DI. Application не импортирует конкретные Unity adapters. Unity-специфические каталоги и persistence находятся в Infrastructure; Composition Root — единственная точка связывания реализации с контрактами. Presentation не пишет напрямую в состояние мира. Не допускать cycles. asmdef для каждой профессии или каждого класса не нужен. Группировка по feature внутри слоя, например Domain/Social/Relationships, а не общие каталоги Managers/Helpers/Models с сотнями несвязанных файлов. Отделять assembly только ради реальной границы зависимости/тестирования.

## 3. Где хранить конкретные файлы
| Файл/тип | Путь (пример, не утверждение о существовании) |
|---|---|
| RelationshipState.cs, RelationshipRules.cs | Runtime/Domain/Social/Relationships/ |
| RecommendCandidateUseCase.cs | Runtime/Application/Simulation/Employment/ |
| CharacterView.cs | Runtime/Presentation/Characters/ |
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
- Нет циклов asmdef, Domain tests выполняются без сцены при соответствующем этапе.
- Удаление Presentation из headless runner не ломает экономику/отношения.
- Два мира можно создать и закрыть последовательно без глобального state leak.
- Demo и Full используют одну структуру, без копий Runtime, UI и World.
- После переноса prefab/scene GUID сохранился; нет Missing Script/потери ссылок.
- Не выполнять масштабную реорганизацию в Task001; сначала inventory и план, затем отдельное разрешение.
