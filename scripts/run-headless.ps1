param([ValidateSet("Debug", "Release")][string]$Configuration = "Release",
      [string]$Seed = "42", [switch]$Ecs, [switch]$Sim)
$ErrorActionPreference = "Stop"
Push-Location (Join-Path $PSScriptRoot "..")
try {
    if ($Ecs -and $Sim) { throw "Choose -Ecs or -Sim, not both." }
    & (Join-Path $PSScriptRoot "build.ps1") -Configuration $Configuration
    if ($Sim) { dotnet "src/SD2.Headless/bin/$Configuration/net10.0/SD2.Headless.dll" --sim --seed $Seed }
    elseif ($Ecs) { dotnet "src/SD2.Headless/bin/$Configuration/net10.0/SD2.Headless.dll" --ecs }
    else { dotnet "src/SD2.Headless/bin/$Configuration/net10.0/SD2.Headless.dll" --demo --seed $Seed }
    if ($LASTEXITCODE -ne 0) { throw "Demo failed ($LASTEXITCODE)" }
} finally { Pop-Location }
