param([string]$OutputDirectory = 'artifacts/T05-T06')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
function Assert-Exit([string]$step) {
    if ($LASTEXITCODE -ne 0) { throw "$step failed (exit $LASTEXITCODE)" }
}
Push-Location $root
try {
    foreach ($project in @('T05.Mod','T05.Rules','T06.Network')) {
        $csproj = "experiments/$project/$project.csproj"
        & dotnet restore $csproj --locked-mode -m:1 /nodeReuse:false
        Assert-Exit "$project restore"
        & dotnet build -c Release --no-restore -m:1 /nodeReuse:false $csproj
        Assert-Exit "$project build"
    }
    $mod = 'experiments/T05.Mod/bin/Release/net10.0/T05.Mod.dll'
    $rules = 'experiments/T05.Rules/bin/Release/net10.0/T05.Rules.dll'
    $net = 'experiments/T06.Network/bin/Release/net10.0/T06.Network.dll'
    $out5 = Join-Path $OutputDirectory 'T05'
    $out6 = Join-Path $OutputDirectory 'T06'
    $run5 = @(& dotnet $rules $mod $out5)
    Assert-Exit 'T05'
    $run5 | Write-Output
    if ($run5 -notcontains 'T05_PASS') { throw 'T05 missing pass marker' }
    & dotnet $rules --verify $mod (Join-Path $out5 'replay.json')
    Assert-Exit 'T05 replay'
    $export = Join-Path $out5 'extracted-rules.json'
    & dotnet $rules --extract (Join-Path $out5 'replay.json') $export
    Assert-Exit 'T05 extract'
    if ((Get-FileHash $export).Hash -ne (Get-FileHash (Join-Path $out5 'effective-rules.json')).Hash) { throw 'Rules mismatch' }
    $run6 = @(& dotnet $net $out6)
    Assert-Exit 'T06'
    $run6 | Write-Output
    if ($run6 -notcontains 'T06_PASS') { throw 'T06 missing pass marker' }
    $replay = @(& dotnet $net --verify-replay (Join-Path $out6 'network-replay.json'))
    Assert-Exit 'T06 replay'
    $replay | Write-Output
    if ($replay -notcontains 'NETWORK_REPLAY_PASS ticks=120 hash=DB0DA153394F61899AF6E5677C68584293D458815E4ACD197BD3295687BEFE46') { throw 'T06 replay hash mismatch' }
    Write-Output 'Phase 00.3.3 technical probes passed.'
} finally { Pop-Location }
