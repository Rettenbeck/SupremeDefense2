param([ValidateSet("Debug", "Release")][string]$Configuration = "Release")
$ErrorActionPreference = "Stop"
Push-Location (Join-Path $PSScriptRoot "..")
try {
    dotnet restore SupremeDefense2.sln --locked-mode -m:1 /nodeReuse:false
    if ($LASTEXITCODE -ne 0) { throw "Restore failed ($LASTEXITCODE)" }
    dotnet build SupremeDefense2.sln -c $Configuration --no-restore -m:1 /nodeReuse:false
    if ($LASTEXITCODE -ne 0) { throw "Build failed ($LASTEXITCODE)" }
} finally { Pop-Location }
