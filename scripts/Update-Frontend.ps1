[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_.-]{0,127}$')]
    [string]$Version,
    [string]$ConfigPath = (Join-Path $PSScriptRoot '../deploy.settings.json')
)

. (Join-Path $PSScriptRoot 'Common.ps1')
$settings = Read-DeploySettings $ConfigPath
Assert-SettingsValues $settings @('bucketName')
$frontendPath = Join-Path $PSScriptRoot '../NoticeBoard.Frontend'
& yc storage s3 cp "$frontendPath/" "s3://$($settings.bucketName)/" --recursive --exclude config.js --cache-control no-cache
if ($LASTEXITCODE -ne 0) { throw 'Не удалось загрузить файлы фронтенда.' }
$temporaryPath = [System.IO.Path]::GetTempFileName()
try {
    $json = @{ apiBaseUrl = ''; frontendVersion = $Version } | ConvertTo-Json -Compress
    [System.IO.File]::WriteAllText($temporaryPath, "export const config = Object.freeze($json);", [System.Text.UTF8Encoding]::new($false))
    & yc storage s3 cp $temporaryPath "s3://$($settings.bucketName)/config.js" --content-type application/javascript --cache-control no-cache
    if ($LASTEXITCODE -ne 0) { throw 'Не удалось обновить версию фронтенда.' }
}
finally { Remove-Item -LiteralPath $temporaryPath -Force }
Write-Host "Фронтенд обновлён до версии $Version."
