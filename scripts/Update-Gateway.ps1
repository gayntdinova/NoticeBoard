[CmdletBinding()]
param([string]$ConfigPath = (Join-Path $PSScriptRoot '../deploy.settings.json'))

. (Join-Path $PSScriptRoot 'Common.ps1')
$settings = Read-DeploySettings $ConfigPath
Assert-SettingsValues $settings @('gatewayId')
$temporaryPath = [System.IO.Path]::GetTempFileName()
try {
    Write-GatewaySpecification $settings $temporaryPath
    $gateway = Invoke-Yc @('serverless', 'api-gateway', 'update', '--id', $settings.gatewayId,
        '--folder-id', $settings.folderId, '--spec', $temporaryPath,
        '--canary-weight', '50', '--canary-variables', "backend=$($settings.containerIds[1])")
    Write-Host "API Gateway обновлён: https://$($gateway.domain)"
}
finally { Remove-Item -LiteralPath $temporaryPath -Force }
