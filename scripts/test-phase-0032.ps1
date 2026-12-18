param([string]$OutputDirectory = 'artifacts/T03')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$hash = 'ED7C6E6E3BDD2DFFE61466876B51AC22C7C8333527EBF5C8C347AF46A71426CD'
function Assert-Exit([string]$step) {
    if ($LASTEXITCODE -ne 0) { throw "$step failed (exit $LASTEXITCODE)" }
}
Push-Location $root
try {
    & dotnet restore experiments/T03.Determinism/T03.Determinism.csproj --locked-mode
    Assert-Exit 'T03 restore'
    $result = @(& dotnet run -c Release --no-restore --project experiments/T03.Determinism/T03.Determinism.csproj -- $OutputDirectory)
    Assert-Exit 'T03 simulation'
    $result | Write-Output
    foreach ($pattern in @('NUMERIC_PASS*','COMMAND_PASS*',"SIM_PASS*hash=$hash","REPLAY_PASS*hash=$hash",'DESYNC_PASS*')) {
        if (-not ($result -like $pattern)) { throw "T03 missing output: $pattern" }
    }
    $replay = Join-Path $OutputDirectory 'replay.json'
    $result = @(& dotnet run -c Release --no-build --project experiments/T03.Determinism/T03.Determinism.csproj -- --replay $replay)
    Assert-Exit 'T03 replay process'
    $result | Write-Output
    if ($result -notcontains "REPLAY_PASS ticks=600 hash=$hash") { throw 'T03 replay mismatch' }
    & dotnet restore experiments/T04.Navigation/T04.Navigation.csproj --locked-mode
    Assert-Exit 'T04 restore'
    $result = @(& dotnet run -c Release --no-restore --project experiments/T04.Navigation/T04.Navigation.csproj)
    Assert-Exit 'T04 navigation'
    $result | Write-Output
    if ($result -notcontains 'NAVIGATION_PASS') { throw 'T04 missing pass marker' }
    Write-Output 'Phase 00.3.2 technical probes passed.'
} finally { Pop-Location }
