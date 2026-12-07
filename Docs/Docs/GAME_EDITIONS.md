# Общая архитектура Demo и Full
v0.4 · новый предлагаемый baseline; сохраняет scope GDD/MVP_SCOPE. Не реализовывать до соответствующей задачи.

## 1. Решение
Один Unity project, одна main codebase, один pipeline сборки. Два shipping artifacts и два Steam App ID. Demo не отдельный форк и не отдельная игра. Dev — конфигурация разработки, а не третья продаваемая редакция. Все багфиксы и правила симуляции общие. Не использовать Steam ownership как источник Edition для отдельного demo executable: edition выбирает проверенный build config. Покупка ведёт к установке Full через Steam, а не превращению demo binary в full.

## 2. Концептуальные типы (псевдокод, не готовый API)
```
GameEdition = Demo | Full
EditionConfig:
  Edition
  MaxPlayedGameMinutes?       // null для Full
  ContentCatalogId
  WorldGenerationProfileId
  EnabledCapabilities
  SaveNamespace
  ExpectedPlatformAppId       // не назначать вымышленные IDs
  StoreTargetAppId
BuildConfiguration:
  Platform
  DevelopmentMode
  BuildProfile
  EditionConfig
```
GameEdition immutable в пределах запущенного процесса. Config asset преобразуется в immutable session policy. Build validation запрещает conflicting config, отсутствующие обязательные ссылки, неверный App ID и debug flags в release. Использовать активный Unity profile + явно выбранную конфигурацию; одно без другого недостаточно. Для local/editor tests разрешены fake platform и test configs; release никогда не читает edition из player-editable settings или аргумента `--full`.

## 3. Разделение ответственности
EditionPolicy отвечает за доступ к capability, контент и продолжительность сессии. Application use cases проверяют его в точке выполнения, UI только отображает доступность и reason code. Generator использует edition-compatible profile. Catalog resolver не возвращает запрещённые definitions; не пытаться использовать отсутствующую ссылку как пустой item. Runtime gameplay остаётся одинаковым, без `if (demo)` в Needs, Relationships, Economy math. Разрешено ограниченное compile-time условие для editor/debug tooling, native SDK и платформенных интеграций. Не использовать define symbol вместо политики действий.

Пример: BuyBusinessUseCase проверяет capability BusinessOwnership, затем обычные условия (деньги, предложение, право владения). Demo UI либо не показывает кнопку, либо выводит честный preview; заблокированное действие не создаёт event, транзакцию или изменения. NPC может работать в кафе в обеих редакциях, если владение кафе как статическая сущность требуется модели. Demo capabilities не должны уничтожать внутренние системы, которыми пользуется общий gameplay.

## 4. Scope
| Параметр | Demo | Full |
|---|---|---|
| Новая жизнь | Неограниченные seed | Неограниченные seed |
| Лимит | 7 игровых дней = 10080 минут от старта (гипотеза) | Нет |
| Мир | 6–8 NPC, 3–4 квартиры, кафе/сквер | 20–24 NPC, 10–14 квартир, 4–5 мест (цели) |
| Карьера | 2 семейства + 1 самостоятельный доход | Расширенные |
| Социальная симуляция | Реальные отношения, память, новости, причинность | Те же правила + контент |
| Жильё | Базовая мебель | Расширенный catalog |
| Предпринимательство, совместное проживание | Не доступны игроку | По MVP_SCOPE |
| Достижения Steam | Не выдавать | После отдельного решения |
| Save | Локальные слоты, export | Локальные слоты, import |
Не сокращать уникальные механики ради демонстрации; ограничить горизонт времени и ассортимент. Не симулировать события о недоступных профессиях/локациях как доступные предложения. Публичный контент должен соответствовать фактическому scope.

## 5. Совместимость миров при продолжении
Основное правило: Full открывает точный снимок Demo мира, не вызывает генератор заново и не заменяет NPC. Выбор между двумя вариантами проверяется до публичного обещания переноса: (A) тот же компактный стартовый мир полностью поддерживается Full, постепенно расширяется обычными событиями; (B) явная версионированная migration добавляет новые участки/вакансии/жителей только в свободные IDs и доступные слоты, без переписывания истории. Рекомендую A как минимальный безопасный baseline. Новый Full world может иметь другое население по умолчанию; продолженный demo world не обязан мгновенно стать миром на 24 NPC. Если нет безопасного расширения, оставить этот мир компактным и предложить новую Full жизнь по желанию. Не обещать миграцию старых прототипных saves.

## 6. Build profiles
Windows_Development (internal, full test config), Windows_Demo_Test (development + demo policy), Windows_Demo_Steam (release demo), Windows_Full_Steam (release full). Физические пути профилей после проверки версии Unity. Сцены Bootstrap/MainMenu/Neighborhood общие, дополнительные — по фактическим нуждам. Build root и content manifests раздельны. Build pipeline валидирует edition и dependencies. Проверить реальные Player build, не только Editor toggle. См. BUILD_PIPELINE и STEAM_INTEGRATION.

## 7. Acceptance
Тот же seed и input в совместимом каталоге до лимита → одинаковые core facts при одинаковом config; отличие ассортимента допускается при разных world profiles. Demo cap не обойти ускорением, ожиданием, sleep, resume, командами. Full не содержит активного лимита. FullOnly asset не попадает в Demo по случайной ссылке (или явно задокументирован как shared). Offline works. Перенос demo save сохраняет ID, деньги, отношения, RNG, события и источник; Full save не загружается обратно в Demo. Ни одна из проверок ещё не выполнена.
