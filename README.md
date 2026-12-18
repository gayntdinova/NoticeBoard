# NoticeBoard

## Приложение

[Открыть NoticeBoard](https://d5di2etve8h66vs4oaei.sive1a5y.apigw.yandexcloud.net/)

## Подготовка

Нужны Yandex CLI, Docker Desktop с Linux containers и .NET SDK 8.
Команды запускаются из корня проекта в PowerShell.

```powershell
yc init
yc container registry configure-docker
```

Настройки — в `deploy.settings.json`. Если `folderId` не заполнен, используется
каталог из профиля `yc`. Другой конфиг передаётся через `-ConfigPath`.
Ключи хранятся в `.secrets`, папка исключена из Git.

## Обновление приложения

Обновление бэкенда и фронтенда:

```powershell
.\scripts\Update-Application.ps1 -Version 1.0.5 -ConfigPath .\deploy.settings.json
```

Скрипт собирает и отправляет образ в реестр, обновляет обе реплики и файлы фронтенда.
Для каждого обновления указывается новая версия. Она отображается внизу страницы;
версия бэкенда и реплика также доступны по `/api/system/info`.

Обновление по отдельности:

```powershell
.\scripts\Update-Containers.ps1 -Version 1.0.5
.\scripts\Update-Frontend.ps1 -Version 1.0.5
```

Флаг `-SkipBuild` пропускает сборку, если образ с этим тегом уже есть локально.
Реплики обновляются последовательно.

## Миграции YDB

Нужен авторизованный ключ сервисного аккаунта с ролью `ydb.editor`
в `.secrets/ydb-key.json`:

```powershell
.\scripts\Update-Database.ps1 -ConfigPath .\deploy.settings.json
```

Другой ключ:

```powershell
.\scripts\Update-Database.ps1 -KeyFile C:\Keys\ydb-key.json
```

Скрипт применяет EF-миграции: создаёт таблицы или обновляет схему.
Если новых миграций нет, ничего не меняется. При запуске API миграции не выполняются.

## Обновление API Gateway

Если изменились ID контейнеров, бакет или маршруты:

```powershell
.\scripts\Update-Gateway.ps1 -ConfigPath .\deploy.settings.json
```

Скрипт заменяет спецификацию шлюза шаблоном `scripts/gateway.template.yaml`
с ID из конфига и распределением 50/50.

## Развёртывание с нуля

В облаке должен быть подключён платёжный аккаунт. Нужны права на создание ресурсов
и назначение ролей. Создание отдельного окружения:

```powershell
$folderJson = yc resource-manager folder create --name noticeboard-check --format json
if ($LASTEXITCODE -ne 0) { throw 'Не удалось создать каталог.' }
$folder = ($folderJson -join "`n") | ConvertFrom-Json

$config = Get-Content deploy.settings.example.json -Raw | ConvertFrom-Json
$config.applicationName = 'noticeboard-check'
$config.folderId = $folder.id
$config | ConvertTo-Json -Depth 10 | Set-Content deploy.check.json -Encoding UTF8

.\scripts\Initialize-Infrastructure.ps1 -ConfigPath .\deploy.check.json
```

Будут созданы сервисные аккаунты, реестр, Serverless YDB, два контейнера, бакет
и API Gateway. ID сохранятся в `deploy.check.json`. Повторный запуск скрипта
использует существующие ресурсы — конфиг перезаписывать не нужно.

В консоли облака создать авторизованный ключ для `noticeboard-check-api`
и сохранить в `.secrets/check-ydb-key.json`. Затем:

```powershell
.\scripts\Update-Database.ps1 -ConfigPath .\deploy.check.json -KeyFile .\.secrets\check-ydb-key.json
.\scripts\Update-Application.ps1 -Version 1.0.0 -ConfigPath .\deploy.check.json
```

Адрес нового приложения:

```powershell
$config = Get-Content deploy.check.json -Raw | ConvertFrom-Json
"https://$($config.gatewayDomain)"
```
