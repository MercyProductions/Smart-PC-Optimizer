param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    dotnet build .\AegisSmartOptimizer.sln -c $Configuration
    dotnet run --project .\tests\Aegis.Tests\Aegis.Tests.csproj -c $Configuration
    $scan = rg "Invoke-WebRequest|Start-BitsTransfer|New-Service|Start-Service|Set-Service|Remove-Item|Stop-Process|Start-Process" -n src\Aegis.Core src\Aegis.Shared src\Aegis.Launcher src\Aegis.Plugins src\Aegis.Services src\Aegis.Diagnostics src\Aegis.Monitoring src\Aegis.Automation src\Aegis.Repair src\Aegis.Data packaging updater --glob '!**/bin/**' --glob '!**/obj/**' --glob '!packaging/release-validation.ps1'
    if ($LASTEXITCODE -eq 0) {
        Write-Error "Release safety scan found suspicious command patterns:`n$scan"
    }

    powershell -ExecutionPolicy Bypass -File .\packaging\build-release.ps1
    $required = @(
        ".\publish\launcher-win-x64\Aegis.Launcher.exe",
        ".\publish\launcher-win-x64\Modules\SmartPCOptimizer\AegisSmartOptimizer.exe",
        ".\publish\service-win-x64\AegisSmartOptimizer.Service.exe"
    )
    foreach ($path in $required) {
        if (-not (Test-Path $path)) {
            throw "Missing release artifact: $path"
        }
    }

    Write-Host "Aegis release validation passed."
}
finally {
    Pop-Location
}
