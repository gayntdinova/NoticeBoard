[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_.-]{0,127}$')]
    [string]$Version,
    [string]$ConfigPath = (Join-Path $PSScriptRoot '../deploy.settings.json'),
    [switch]$SkipBuild
)

. (Join-Path $PSScriptRoot 'Common.ps1')
foreach ($command in @('docker', 'yc')) { Get-Command $command -ErrorAction Stop | Out-Null }
$settings = Read-DeploySettings $ConfigPath
Assert-SettingsValues $settings @('registryId', 'ydbHost', 'databasePath')
Assert-TwoContainers $settings
if ($settings.ydbHost -match '[,;]' -or $settings.databasePath -match '[,;]') {
    throw 'Хост и путь базы не должны содержать запятые или точки с запятой.'
}
$accountId = Get-ApiServiceAccountId $settings
foreach ($containerId in $settings.containerIds) {
    $container = Invoke-Yc @('serverless', 'container', 'get', '--id', $containerId, '--folder-id', $settings.folderId)
    if ($container.folder_id -ne $settings.folderId) { throw "Контейнер $containerId находится в другом каталоге." }
}
$repositoryRoot = Split-Path $PSScriptRoot -Parent
$image = "cr.yandex/$($settings.registryId)/$($settings.applicationName)-api:$Version"
$connectionString = "Host=$($settings.ydbHost);Port=$($settings.ydbPort);Database=$($settings.databasePath);UseTls=true;EnableMetadataCredentials=true"

Push-Location $repositoryRoot
try {
    if (-not $SkipBuild) {
        & docker build --platform linux/amd64 --provenance=false -f NoticeBoard.Api/Dockerfile -t $image .
        if ($LASTEXITCODE -ne 0) { throw 'Не удалось собрать Docker-образ.' }
    }
    & docker push $image
    if ($LASTEXITCODE -ne 0) { throw 'Не удалось отправить Docker-образ в реестр.' }

    for ($index = 0; $index -lt $settings.containerIds.Count; $index++) {
        $replicaId = "replica-$($index + 1)"
        Write-Host "Обновление $replicaId до версии $Version"
        $null = Invoke-Yc @(
            'serverless', 'container', 'revision', 'deploy',
            '--container-id', $settings.containerIds[$index],
            '--folder-id', $settings.folderId,
            '--image', $image, '--runtime', 'http',
            '--service-account-id', $accountId,
            '--memory', $settings.memory,
            '--cores', [string]$settings.cores,
            '--core-fraction', [string]$settings.coreFraction,
            '--execution-timeout', $settings.executionTimeout,
            '--concurrency', [string]$settings.concurrency,
            '--min-instances', '0',
            '--environment', "ConnectionStrings__Ydb=$connectionString,BACKEND_VERSION=$Version,REPLICA_ID=$replicaId",
            '--metadata-options', 'gce-http-endpoint=enabled,aws-v1-http-endpoint=disabled',
            '--log-folder-id', $settings.folderId
        )
    }
    Write-Host "Все реплики обновлены до версии $Version."
}
finally { Pop-Location }
