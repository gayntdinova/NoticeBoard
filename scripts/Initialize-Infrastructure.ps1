[CmdletBinding()]
param(
    [string]$ConfigPath = (Join-Path $PSScriptRoot '../deploy.settings.json')
)

. (Join-Path $PSScriptRoot 'Common.ps1')
Get-Command yc -ErrorAction Stop | Out-Null
$settings = Read-DeploySettings $ConfigPath
$ConfigPath = [System.IO.Path]::GetFullPath($ConfigPath)

function Get-OrCreateResource {
    param([string[]]$Group, [string]$Name, [string]$Id, [string[]]$CreateArguments = @())

    if ($Id) {
        $resource = Invoke-Yc ($Group + @('get', '--id', $Id, '--folder-id', $settings.folderId))
    }
    else {
        $resources = @(Invoke-Yc ($Group + @('list', '--folder-id', $settings.folderId)))
        $matches = @($resources | Where-Object { $_.name -eq $Name })
        if ($matches.Count -gt 1) { throw "Найдено несколько ресурсов $Name. Укажите ID в конфиге." }
        if ($matches.Count -eq 1) { $resource = $matches[0] }
        else {
            Write-Host "Создание $Name"
            $resource = Invoke-Yc ($Group + @('create', '--name', $Name, '--folder-id', $settings.folderId) + $CreateArguments)
        }
    }
    if ($resource.folder_id -ne $settings.folderId) { throw "Ресурс $Name находится в другом каталоге." }
    return $resource
}

Save-DeploySettings $settings $ConfigPath
$name = $settings.applicationName
$apiAccount = Get-OrCreateResource @('iam', 'service-account') "$name-api" $settings.apiServiceAccountId
$settings.apiServiceAccountId = $apiAccount.id
Save-DeploySettings $settings $ConfigPath
$gatewayAccount = Get-OrCreateResource @('iam', 'service-account') "$name-gateway" $settings.gatewayServiceAccountId
$settings.gatewayServiceAccountId = $gatewayAccount.id
Save-DeploySettings $settings $ConfigPath

foreach ($binding in @(
    @{ Account = $apiAccount.id; Role = 'ydb.editor' },
    @{ Account = $apiAccount.id; Role = 'container-registry.images.puller' },
    @{ Account = $gatewayAccount.id; Role = 'serverless-containers.containerInvoker' },
    @{ Account = $gatewayAccount.id; Role = 'storage.viewer' }
)) {
    $null = Invoke-Yc @('resource-manager', 'folder', 'add-access-binding', $settings.folderId,
        '--role', $binding.Role, '--subject', "serviceAccount:$($binding.Account)")
}

$registry = Get-OrCreateResource @('container', 'registry') "$name-registry" $settings.registryId
$settings.registryId = $registry.id
Save-DeploySettings $settings $ConfigPath
$database = Get-OrCreateResource @('ydb', 'database') "$name-db" $settings.databaseId @('--serverless', '--sls-provisioned-rcu', '0')
$settings.databaseId = $database.id
Save-DeploySettings $settings $ConfigPath
$deadline = [DateTime]::UtcNow.AddMinutes(15)
while ($database.status -ne 'RUNNING') {
    if ($database.status -notin @('PROVISIONING', 'STARTING', 'UPDATING')) {
        throw "База находится в состоянии $($database.status). Проверьте её в консоли."
    }
    if ([DateTime]::UtcNow -gt $deadline) { throw 'Истекло время ожидания готовности YDB. Повторите запуск позже.' }
    Write-Host 'Ожидание готовности YDB...'
    Start-Sleep -Seconds 10
    $database = Invoke-Yc @('ydb', 'database', 'get', '--id', $settings.databaseId, '--folder-id', $settings.folderId)
}
$endpoint = [Uri]$database.endpoint
$pathMatch = [regex]::Match($endpoint.Query, '(?:^\?|&)database=([^&]+)')
if ($endpoint.Scheme -ne 'grpcs' -or -not $pathMatch.Success) {
    throw 'Не удалось определить TLS-адрес YDB и путь базы из endpoint.'
}
$settings.ydbHost = $endpoint.Host
$settings.ydbPort = $endpoint.Port
$settings.databasePath = [Uri]::UnescapeDataString($pathMatch.Groups[1].Value)
Save-DeploySettings $settings $ConfigPath

if (@($settings.containerIds).Count -notin @(0, 2)) { throw 'containerIds должен быть пустым или содержать два ID.' }
$containers = @()
foreach ($index in 0..1) {
    $existingId = ''
    if (@($settings.containerIds).Count -eq 2) { $existingId = $settings.containerIds[$index] }
    $container = Get-OrCreateResource @('serverless', 'container') "$name-api-$($index + 1)" $existingId
    $containers += $container.id
}
$settings.containerIds = $containers
Save-DeploySettings $settings $ConfigPath

if (-not $settings.bucketName) { $settings.bucketName = "$name-frontend-$($settings.folderId)" }
$buckets = @(Invoke-Yc @('storage', 'bucket', 'list', '--folder-id', $settings.folderId))
if (@($buckets | Where-Object { $_.name -eq $settings.bucketName }).Count -eq 0) {
    $null = Invoke-Yc @('storage', 'bucket', 'create', '--name', $settings.bucketName,
        '--folder-id', $settings.folderId, '--default-storage-class', 'standard', '--max-size', '1073741824')
}
Save-DeploySettings $settings $ConfigPath

$specificationPath = [System.IO.Path]::GetTempFileName()
try {
    Write-GatewaySpecification $settings $specificationPath
    $gateway = Get-OrCreateResource @('serverless', 'api-gateway') "$name-gateway" $settings.gatewayId @(
        '--spec', $specificationPath, '--canary-weight', '50',
        '--canary-variables', "backend=$($settings.containerIds[1])", '--log-folder-id', $settings.folderId
    )
    $settings.gatewayId = $gateway.id
    $settings.gatewayDomain = $gateway.domain
    Save-DeploySettings $settings $ConfigPath
}
finally { Remove-Item -LiteralPath $specificationPath -Force }

Write-Host "Инфраструктура готова. Настройки: $ConfigPath"
Write-Host 'Далее примените миграции через Update-Database.ps1 и опубликуйте приложение через Update-Application.ps1.'
