param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$publish = Join-Path $root "publish\$Runtime"
$servicePublish = Join-Path $root "publish\service-$Runtime"
$launcherPublish = Join-Path $root "publish\launcher-$Runtime"

dotnet publish "$root\src\AegisSmartOptimizer\AegisSmartOptimizer.csproj" `
    -c $Configuration `
    -r $Runtime `
    --self-contained false `
    -p:PublishSingleFile=false `
    -o $publish

dotnet publish "$root\src\AegisSmartOptimizer.Service\AegisSmartOptimizer.Service.csproj" `
    -c $Configuration `
    -r $Runtime `
    --self-contained false `
    -p:PublishSingleFile=false `
    -o $servicePublish

dotnet publish "$root\src\Aegis.Launcher\Aegis.Launcher.csproj" `
    -c $Configuration `
    -r $Runtime `
    --self-contained false `
    -p:PublishSingleFile=false `
    -o $launcherPublish

$launcherModulePath = Join-Path $launcherPublish "Modules\SmartPCOptimizer"
New-Item -ItemType Directory -Force -Path $launcherModulePath | Out-Null
Copy-Item -Path (Join-Path $publish "*") -Destination $launcherModulePath -Recurse -Force

Write-Host "Published to $publish"
Write-Host "Published service host to $servicePublish"
Write-Host "Published launcher to $launcherPublish"
Write-Host "Signing placeholder: run packaging\signing\sign-release.ps1 after certificate setup."
Write-Host "Installer placeholder: compile packaging\installer\AegisSmartOptimizer.iss with Inno Setup. The service binary is included but not silently installed."
