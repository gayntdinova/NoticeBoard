[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_.-]{0,127}$')]
    [string]$Version,
    [string]$ConfigPath = (Join-Path $PSScriptRoot '../deploy.settings.json'),
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Update-Containers.ps1') -Version $Version -ConfigPath $ConfigPath -SkipBuild:$SkipBuild
& (Join-Path $PSScriptRoot 'Update-Frontend.ps1') -Version $Version -ConfigPath $ConfigPath
Write-Host "Приложение обновлено до версии $Version."
