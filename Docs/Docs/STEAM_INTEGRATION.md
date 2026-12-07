# Steamworks: приложение, демо, выпуск и интеграция
v0.4 · официальные страницы проверены 07.12.2026; перед релизом сверить изменения. Реальных App ID, аккаунта партнёра и настроек проекта в распоряжении нет.

## 1. Модель Steam
Создать основной продукт, а из его Steamworks landing page добавить связанное Demo. У демо собственные App ID, depots, конфигурация, release checklist и build review. Для каждой редакции отдельный Windows depot на старте; не использовать общий depot как обязательную зависимость дорелизного демо. Shared depots и shared cloud — опциональные оптимизации после выхода Full, согласно документации Valve. Источник: https://partner.steamgames.com/doc/store/application/demos .

Реестр (заполнить из Steamworks, не угадывать): FullAppId, DemoAppId, FullWindowsDepotId, DemoWindowsDepotId, test branch, launch executable, productName, cloud config status. IDs не являются секретами, но аккаунт, пароли, Steam Guard, токены не хранить в репозитории.

## 2. Platform boundary
Концептуально Application задаёт небольшой порт IPlatformServices: availability, OpenFullGameStore(), optional achievements, user/account scope for storage (если SDK внедрён). Infrastructure/Platform/Steam — адаптер фактически установленного SDK/wrapper. Offline adapter для standalone/dev. Не добавлять Steamworks.NET или Facepunch до согласования и проверки совместимости. Инициализация и callbacks по документации выбранной версии, shutdown один раз. Не вызывать Steam из Domain, не делать рынок труда зависимым от сетевой доступности. Ошибка Steam API не уничтожает сессию; offline policy и доступ к установленной игре проверяются отдельно с реальным Steam client. Не обещать режим обхода лицензии; демо ограничено локальной edition policy. Если используется Steam DRM, конфигурация по app-specific требованиям Valve, не обязательна на старте.

Store CTA: overlay на FullAppId при доступности; fallback явная кнопка открыть официальный store URL, только после получения реального ID, не автоматически. В demo не выдавать Steam achievements; прогресс сохраняется доменными facts, возможна выдача в Full после импорта и отдельной проверки требований. Steam Cloud не обязателен для MVP, см. DEMO_SAVE_TRANSFER.

## 3. SteamPipe
Официальное руководство: https://partner.steamgames.com/doc/sdk/uploading . Использовать Steamworks SDK ContentBuilder/SteamPipeGUI или SteamCMD. Отдельный app build config для Demo и Full; mappings только на соответствующий проверенный output. `ContentRoot`, `BuildOutput`, `AppID`, `Depots` задавать по реальной настройке, не включать весь repo. Test branch сначала, не ставить build live на public default без разрешения. Отдельный build account с минимальными полномочиями; хранить credentials вне repo, не передавать в логи или Codex prompt. Проверить launch options, executable, package ownership на чистом аккаунте. Developer account может владеть обоими приложениями и скрыть ошибки проверки владения; протестировать отдельный demo-only account при наличии подходящих ключей/доступа.

## 4. Store и выпуск
- Основная страница Coming Soon до публикации дорелизного demo; реальные скриншоты и описание обещания игры, без обещания непроверенного переноса saves.
- Demo store presence: выбрать кнопку на основной странице либо отдельную demo page. Отдельная страница поддерживает собственные отзывы; публиковать только фактические механики демо. Для начала рекомендую отдельную страницу при наличии качественных demo-specific материалов; иначе кнопка на основной странице.
- Выполнить store и build checklists для каждого приложения, Content Survey включая фактическое использование AI. Публичный релиз после ручного подтверждения владельцем.
- После выхода demo проверить отображение Download Demo на основной странице; при необходимости перепубликовать основную страницу и настройку Associated Demos. Уведомление wishlist — одноразовая возможность в установленное Valve окно (на дату проверки 14 дней после первого запуска демо), не гарантирует продажи; сверить перед действием.
- Steam Next Fest: выбирать подходящее событие по актуальной eligibility; не обещать участие, не хардкодить даты. Не выключать публичное демо автоматически после фестиваля; решение по данным и обратной связи.
- Full release: проверить перенос demo, независимый install/update, launch offline, достижения/Cloud если заявлены. Обновить описание demo и CTA. Не заменять демо Full executable или наоборот.

## 5. Проверки
| Case | Expected |
|---|---|
| Demo-only Steam account | Может установить/играть demo; Full доступен через покупку |
| Full owner | Full edition без лимита, demo не превращается в Full |
| Both installed | Отдельные saves; import явный |
| Overlay unavailable | Игра остаётся играбельной, CTA fallback |
| Steam unavailable | Предусмотренное offline поведение; нет потери save |
| Wrong App ID / depot | Build validator rejects; не загружать |
| Update/rollback | Не теряет save, incompatibility handled |
| Clean install | Нет dev files, missing DLL, missing localization |

Источники: https://partner.steamgames.com/doc/store/application/demos ; https://partner.steamgames.com/doc/features/cloud ; https://partner.steamgames.com/doc/sdk/uploading ; https://partner.steamgames.com/doc/store/releasing . Все Steam операции пока NOT RUN. Это руководство для будущей настройки, не факт публикации.
