# Каталог анимаций и контракт взаимодействий

v0.3 · список нужных семантических ключей, НЕ список реально найденных FBX clips. Точные имена, GUID и условия использования заполнить после импорта. Источники-кандидаты: Modular Men/Women, Universal Animation Library 1/2, Mixamo; SUPPORT_ASSETS. Все строки сейчас UNVERIFIED.

| Семантический ID | Назначение | Тип | Fallback до проверки |
|---|---|---|---|
| idle | Ожидание | loop | Базовая стойка |
| walk | Перемещение | loop | Проверенный locomotion |
| run | Быстрое перемещение | loop | walk, без ложной скорости |
| turn | Поворот | transition | Плавный yaw |
| sit_enter / sit_loop / sit_exit | Стул, диван | enter/loop/exit | Не объявлять готовым без позы |
| sleep_enter / sleep_loop / sleep_exit | Кровать | enter/loop/exit | Логическое действие в debug, не для релиза |
| eat / drink | Еда | loop | Универсальная hand interaction |
| cook | Кухня | loop | Упрощённый жест у столешницы |
| wash | Гигиена | loop | Взаимодействие с приватностью |
| type / read | Работа и досуг | loop | Сидячая поза с проверенным жестом |
| talk / listen | Разговор | loop | Нейтральные верхние слои |
| wave / handshake | Знакомство | one-shot | wave без физического контакта |
| hug / kiss | Романтика | paired | Отложить, если контакт выглядит плохо |
| happy / sad / angry | Эмоции | one-shot | Иконка эмоции |
| pick_up / put_down / carry | Предметы | transition/loop | Предмет не телепортировать на глазах без решения |
| exercise | Спорт | loop | Действие после демо при наличии клипа |
| phone | Телефон | loop | Нейтральная поза |

## Реестр фактических клипов
Для каждого ключа заполнить: pack, relative clip path/GUID, license record, rig/avatar, duration, loop, root motion, pose offsets, masks, event markers, IK sockets, tested model IDs, status, issues. Не привязывать gameplay к строковому имени Animator state. Маппинг animation semantic ID → проверенный clip через presentation catalog. Если клипа нет, статус MISSING, а не выдуманное имя.

## Исполнение
Domain action управляет временем и commit; Animator не является единственным источником завершения/награды. Для locomotion сначала in-place + NavMesh; root motion только при согласованной стратегии. Interaction anchor задаёт точную позицию/ориентацию. Руки и предметы — sockets, IK после проверки rig. При отмене гарантирован выход из позы и освобождение слота. Для двух персонажей paired action резервирует оба места и согласие; отсутствие одного участника корректно завершает/отменяет действие. На высокой скорости допустимо сократить визуальные переходы, не менять результат симуляции.

## Приёмка
Проверить клип на обоих базовых rig, loop seam, положение ног/рук, вход/выход, cancel в каждой фазе, ×1/×10, смену одежды и save/load. Отчёт по каждому ключу: PASS/FAIL/NOT RUN, скрин/видео при наличии. Для публичного демо нельзя оставлять обязательное действие с грубым debug fallback.
