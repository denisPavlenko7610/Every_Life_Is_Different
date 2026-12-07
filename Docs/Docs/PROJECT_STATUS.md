# Статус проекта

Обновлено 07.12.2026. Источник правды по списку работ — `Docs/Tasks/TASK_LIST.md` (выполненные задачи из него удаляются).

| Область | Статус | Подтверждение |
|---|---|---|
| Unity 7 `7000.0.0a23`, URP, VContainer, Input System, AI Navigation | PASS | компиляция без ошибок |
| Task 001 (визуальный прототип) | ЖДЁТ приёмки владельца (стиль улицы) | `Task001_Report.md` |
| Task 002 (клик-перемещение, 3 действия) | ЖДЁТ визуальной приёмки владельца | `Task002_Report.md`; EditMode 53/53 PASS, PlayMode 10/10 PASS, повторная генерация PASS; мышиные клики и визуальная проверка — NOT RUN |
| Структурирование Interaction | ВЫПОЛНЕНО по утверждённому плану | `LifeSim.Interaction`, D28; EditMode 53/53 PASS, PlayMode 10/10 PASS; Rider `.sln` lock errors описаны в `Task002_Report.md` |
| Task 003 (пакет решений) | ВЫПОЛНЕНА | `Task003_Report.md`, DECISIONS D20–D27 |
| Task 004 (гигиена репозитория) | ВЫПОЛНЕНА | `Task004_Report.md`; коммиты `45d095f69`, `e4b06dd66`; консоль без `IOException`; push не выполнялся |
| Task 005 (ID каталога, привязки предметов сцены) | ВЫПОЛНЕНА, ждёт визуальной приёмки | `Task005_Report.md`; EditMode 54/54 PASS, PlayMode 10/10 PASS, сцена пересобрана, консоль 0 ошибок |
| Task 006 (валидатор GameData) | ВЫПОЛНЕНА | `Task006_Report.md`; EditMode 102/102 PASS; меню и CLI проверены, batch NOT RUN; на текущих данных 131 ошибка (130 — еда без `AssetBindings`) |
| GameData v0.5 | в Unity не импортирован; 7 строк `AssetBindings` = `VERIFIED` (House Interior, CC0), остальные 551 `UNVERIFIED`; в дереве 558 строк привязок, обзор считал 95 | `Task005_Report.md`, `GameDataReview_v05.md` |
| Остальное (часы, потребности, деньги, ИИ, сейвы, генератор, сборки, Steam) | не реализовано | — |

## Блокеры

- Визуальная приёмка Task 002 и пересборки Task 005; решение по моделям сцены (Sushi Kit без лицензии против CC0-привязок).
- Лицензия Sushi Restaurant Kit, Phosphor Icons, Human Basic Motions, Dynamic Weather System не подтверждена локально.

## Следующий шаг

Задача 007 (импорт определений v1) после решений владельца по находкам `Task006_Report.md` (привязки еды, `Traits.csv:25`, `CATALOG_INDEX.md`). Открыто: политика LFS для сырых паков.
