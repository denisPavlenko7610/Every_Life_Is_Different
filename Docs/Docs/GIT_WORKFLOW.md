# Git, ревью и безопасная работа с Codex
v0.4 · использовать при новом проекте или после проверки действующих соглашений.

## Что хранить
Assets и .meta, Packages/manifest.json + packages-lock.json, ProjectSettings, исходный код, тесты, документацию, разрешённые лицензией реально необходимые ресурсы. Visible Meta Files и Force Text для Unity serialization — проверить настройки перед изменением. Не трогать сторонние .meta при обновлении. Vendor license может запрещать redistributing raw assets: репозиторий private, проверить право доступа участников; если сырой пакет нельзя хранить, использовать согласованный local import workflow и документировать восстановление. Не публиковать исходники сторонних ассетов в портфолио.

Пример .gitignore для сверки, не автоматическое замещение существующего:
```
/[Ll]ibrary/
/[Tt]emp/
/[Oo]bj/
/[Ll]ogs/
/[Uu]ser[Ss]ettings/
/[Bb]uilds/
/[Bb]uild/
/MemoryCaptures/
/.vs/
/.idea/
*.csproj
*.sln
*.user
*.pidb
*.suo
*.tmp
steam_appid.txt
.env
```
Не игнорировать весь ProjectSettings, Packages или .meta. Не добавлять blanket `*.asset`. Локальные downloads, credentials и реальные saves — вне repo. Не игнорировать синтетические test fixtures.

## Git LFS
Если repo содержит большие бинарные FBX/PSD/WAV/PNG/EXR/видеофайлы, оценить объём и квоты LFS; выбрать patterns по измеренному размеру. Пример `*.fbx filter=lfs diff=lfs merge=lfs -text` в .gitattributes только после подтверждения LFS. Текстовые Unity YAML (.unity/.prefab/.asset) не переводить все в LFS; .meta обычный текст. Не мигрировать историю автоматически: это disruptive операция. Проверить fresh clone, LFS pull, отсутствие pointer files вместо моделей. UnityYAMLMerge можно настроить для сцен/prefab, но после merge всё равно проверить в Editor. Не редактировать сцену одним агентом параллельно с владельцем.

## Ветки и задачи
main — рабочая база; `feature/002-character-interactions`, `fix/...` по желанию владельца. Один task — один небольшой логический diff; не коммитить без разрешения. Прежде чем редактировать: git status, read relevant docs, перечислить файлы/риски. Не применять reset --hard, clean -fd, force push, массовое форматирование, auto-reimport целой библиотеки. Если есть незакоммиченные изменения, работать вокруг них и сообщить о конфликте.

## Ревью и восстановление
Diff: нет secrets, binaries без лицензии, unwanted scenes/settings/package changes. Тесты и ошибки фактические. При конфликте Unity YAML не генерировать GUID и не принимать обе стороны механически. Сверить prefab references и scene open. Перед массовой миграцией ресурсов отдельный commit/backup и разрешение владельца. После задачи обновить PROJECT_STATUS, task report; архитектурное решение — DECISIONS только после согласования. Документация не должна описывать непроверенную функцию как реализованную.

## CI (позже)
Начать с локальных проверок Unity; при необходимости добавить CI с лицензией Unity, pinned editor/package versions, LFS checkout, separate cache, tests artifacts, nonzero errors. Build artifacts вне Git; credentials в защищённых secret store, no upload/publish by default. CI runner не зависит от персональных абсолютных путей. Не внедрять CI, если это не текущая задача.
