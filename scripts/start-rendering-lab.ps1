param([Parameter(Mandatory=$true)][string]$GodotExe)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$engine = (Resolve-Path -LiteralPath $GodotExe).Path
function Assert-Exit([string]$step) {
    if ($LASTEXITCODE -ne 0) { throw "$step failed (exit $LASTEXITCODE)" }
}
Push-Location $root
try {
    $project = 'experiments/T07.Rendering'
    & dotnet restore "$project/T07.Rendering.csproj" --locked-mode -m:1 /nodeReuse:false
    Assert-Exit 'Restore'
    & dotnet build "$project/T07.Rendering.csproj" -c Debug --no-restore -m:1 /nodeReuse:false
    Assert-Exit 'Build'
    & $engine --headless --path $project --editor --import
    Assert-Exit 'Godot import'
    & $engine --path $project
    Assert-Exit 'Rendering lab'
} finally { Pop-Location }
