# Publishes LaunchR as a self-contained single-file Windows x64 executable.
# Usage:  powershell -ExecutionPolicy Bypass -File scripts\publish.ps1
param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [string]$Output = 'dist'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    dotnet publish src/LaunchR.App/LaunchR.csproj `
        -c $Configuration `
        -r $Runtime `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=None `
        -p:DebugSymbols=false `
        -o $Output `
        --nologo
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE"
    }
    $exe = Join-Path (Join-Path $root $Output) 'LaunchR.exe'
    if (-not (Test-Path $exe)) {
        throw "Publish finished but $exe was not found."
    }
    $sizeMb = [math]::Round((Get-Item $exe).Length / 1MB, 1)
    Write-Host "Published $exe ($sizeMb MB)"
}
finally {
    Pop-Location
}
