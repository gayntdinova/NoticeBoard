[CmdletBinding()]
param(
    [string]$KeyFile = (Join-Path $PSScriptRoot '../.secrets/ydb-key.json'),
    [string]$ConfigPath = (Join-Path $PSScriptRoot '../deploy.settings.json')
)

. (Join-Path $PSScriptRoot 'Common.ps1')
$settings = Read-DeploySettings $ConfigPath
Assert-SettingsValues $settings @('ydbHost', 'databasePath')
if ($settings.ydbHost -match '[;]' -or $settings.databasePath -match '[;]') {
    throw 'Хост и путь базы не должны содержать точку с запятой.'
}

Get-Command dotnet -ErrorAction Stop | Out-Null
$keyPath = (Resolve-Path -LiteralPath $KeyFile -ErrorAction Stop).Path
if (-not (Test-Path -LiteralPath $keyPath -PathType Leaf)) {
    throw 'Укажите файл авторизованного ключа сервисного аккаунта.'
}
if ($keyPath.Contains(';')) {
    throw 'Путь к ключу не должен содержать точку с запятой.'
}

$repositoryRoot = Split-Path $PSScriptRoot -Parent
$previousConnection = [Environment]::GetEnvironmentVariable('ConnectionStrings__Ydb', 'Process')

Push-Location $repositoryRoot
try {
    $env:ConnectionStrings__Ydb = "Host=$($settings.ydbHost);Port=$($settings.ydbPort);Database=$($settings.databasePath);UseTls=true;ServiceAccountKeyFilePath=$keyPath"

    & dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'Не удалось восстановить dotnet-ef.' }

    & dotnet ef database update --project NoticeBoard.Infrastructure --startup-project NoticeBoard.Infrastructure
    if ($LASTEXITCODE -ne 0) { throw 'Не удалось применить миграции YDB.' }

    Write-Host 'Схема YDB обновлена.'
}
finally {
    [Environment]::SetEnvironmentVariable('ConnectionStrings__Ydb', $previousConnection, 'Process')
    Pop-Location
}
