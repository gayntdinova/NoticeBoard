Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Invoke-Yc {
    param([string[]]$Arguments)

    $result = & yc @Arguments --format json
    if ($LASTEXITCODE -ne 0) { throw "Ошибка команды yc $($Arguments[0]) $($Arguments[1])." }
    if ($result) {
        $parsed = ($result -join "`n") | ConvertFrom-Json
        return $parsed
    }
}

function Read-DeploySettings {
    param([string]$Path)

    $settings = Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json
    $template = Get-Content -LiteralPath (Join-Path $PSScriptRoot '../deploy.settings.example.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    foreach ($property in $template.PSObject.Properties) {
        if ($settings.PSObject.Properties.Name -notcontains $property.Name) {
            throw "В конфиге отсутствует поле $($property.Name). Сверьте его с deploy.settings.example.json."
        }
    }
    if ($settings.applicationName -notmatch '^[a-z][a-z0-9-]{1,39}[a-z0-9]$') {
        throw 'applicationName должен содержать 3-41 символ: строчные латинские буквы, цифры и дефисы.'
    }
    if ([string]::IsNullOrWhiteSpace($settings.folderId)) {
        $folder = & yc config get folder-id
        if ($LASTEXITCODE -ne 0) { throw 'Не удалось прочитать folder-id из профиля yc.' }
        $settings.folderId = ($folder -join "`n").Trim()
        if (-not $settings.folderId) { throw 'Укажите folderId в конфиге или текущем профиле yc.' }
    }
    return $settings
}

function Save-DeploySettings {
    param($Settings, [string]$Path)

    $absolutePath = [System.IO.Path]::GetFullPath($Path)
    $temporaryPath = "$absolutePath.tmp"
    $json = $Settings | ConvertTo-Json -Depth 10
    [System.IO.File]::WriteAllText($temporaryPath, $json, [System.Text.UTF8Encoding]::new($false))
    Move-Item -LiteralPath $temporaryPath -Destination $absolutePath -Force
}

function Assert-SettingsValues {
    param($Settings, [string[]]$Names)

    foreach ($name in $Names) {
        if ([string]::IsNullOrWhiteSpace([string]$Settings.$name)) {
            throw "Заполните $name в конфиге или запустите Initialize-Infrastructure.ps1."
        }
    }
}

function Assert-TwoContainers {
    param($Settings)

    if (@($Settings.containerIds).Count -ne 2 -or
        @($Settings.containerIds | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -gt 0 -or
        @($Settings.containerIds | Select-Object -Unique).Count -ne 2) {
        throw 'В containerIds нужны ID двух разных контейнеров.'
    }
}

function Get-ApiServiceAccountId {
    param($Settings)

    if ($Settings.apiServiceAccountId) { return $Settings.apiServiceAccountId }
    $account = Invoke-Yc @('iam', 'service-account', 'get', '--name', "$($Settings.applicationName)-api", '--folder-id', $Settings.folderId)
    return $account.id
}

function Write-GatewaySpecification {
    param($Settings, [string]$Path)

    Assert-TwoContainers $Settings
    Assert-SettingsValues $Settings @('gatewayServiceAccountId', 'bucketName')
    $specification = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'gateway.template.yaml') -Raw -Encoding UTF8
    foreach ($pair in @{
        '__FIRST_CONTAINER__' = $Settings.containerIds[0]
        '__SECOND_CONTAINER__' = $Settings.containerIds[1]
        '__GATEWAY_ACCOUNT__' = $Settings.gatewayServiceAccountId
        '__BUCKET__' = $Settings.bucketName
    }.GetEnumerator()) {
        $specification = $specification.Replace($pair.Key, ($pair.Value | ConvertTo-Json -Compress))
    }
    [System.IO.File]::WriteAllText($Path, $specification, [System.Text.UTF8Encoding]::new($false))
}
