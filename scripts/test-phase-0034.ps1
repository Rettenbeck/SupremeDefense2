param(
    [string]$GodotExe = '',
    [ValidateSet('Debug','Release')][string]$Configuration = 'Release',
    [ValidateSet('all','render')][string]$Suite = 'all',
    [string]$OutputDirectory = 'artifacts/T08',
    [switch]$Benchmark
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($GodotExe) { $GodotExe = (Resolve-Path -LiteralPath $GodotExe).Path }
if ($Benchmark -and $Configuration -ne 'Release') { throw 'Use Release for benchmarks.' }
function Assert-Exit([string]$step) {
    if ($LASTEXITCODE -ne 0) { throw "$step failed (exit $LASTEXITCODE)" }
}
Push-Location $root
try {
    $project = 'experiments/T08.Harness/T08.Harness.csproj'
    & dotnet restore $project --locked-mode -m:1 /nodeReuse:false
    Assert-Exit 'Runner restore'
    & dotnet build $project -c $Configuration --no-restore -m:1 /nodeReuse:false
    Assert-Exit 'Runner build'
    $dll = "experiments/T08.Harness/bin/$Configuration/net10.0/T08.Harness.dll"
    $runOut = Join-Path $OutputDirectory ("tests-" + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
    $opts = @('--suite',$Suite,'--config',$Configuration,'--out',$runOut)
    if ($GodotExe) { $opts += @('--godot',$GodotExe) }
    & dotnet $dll @opts
    Assert-Exit 'Technical regression suite'
    if ($Benchmark) {
        & dotnet $dll --benchmark (Join-Path $runOut 'benchmark')
        Assert-Exit 'CPU benchmark'
    }
    Write-Output "Reports: $runOut"
} finally { Pop-Location }
