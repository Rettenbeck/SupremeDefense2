param([string]$GodotExe = "")
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$expectedRuntime = 'D3C61576D53F025E4CB8050B2691D999BF94B6DB93611A2278BF3CA9DF6E1CA3'
$expectedEcs = 'C992E8C0E7B19FC41054138A7C1EC141821D5F775247C0CFBB61ED9D186B6EDE'

function Assert-Exit([string]$step) {
    if ($LASTEXITCODE -ne 0) { throw "$step failed (exit $LASTEXITCODE)" }
}
function Assert-Hashes($lines) {
    if (($lines -notcontains "SD2_PROBE_HASH=$expectedRuntime") -or
        ($lines -notcontains "SD2_ARCH_HASH=$expectedRuntime")) { throw "T01 hash mismatch" }
}

if ($GodotExe) { $GodotExe = (Resolve-Path -LiteralPath $GodotExe).Path }
Push-Location $root
try {
    & dotnet --version
    Assert-Exit 'SDK'
    $cli = @(& dotnet run -c Release --project experiments/T01.Runtime/ProbeCli/ProbeCli.csproj)
    Assert-Exit 'T01 CLI'
    $cli | Write-Output
    Assert-Hashes $cli

    & dotnet restore experiments/T02.Ecs/T02.Ecs.csproj --locked-mode
    Assert-Exit 'T02 restore'
    $ecs = @(& dotnet run -c Release --project experiments/T02.Ecs/T02.Ecs.csproj --no-restore)
    Assert-Exit 'T02 ECS'
    $ecs | Write-Output
    $rows = @($ecs | Where-Object { $_ -like '{"candidate":*' } | ForEach-Object { $_ | ConvertFrom-Json })
    if ($rows.Count -ne 4 -or @($rows | Where-Object { $_.hash -ne $expectedEcs -or -not $_.roundtrip }).Count -ne 0) {
        throw 'T02 candidate result mismatch'
    }
    & dotnet restore experiments/T02.Mod/T02.Mod.csproj --locked-mode
    Assert-Exit 'T02 mod restore'
    & dotnet build -c Release --no-restore experiments/T02.Mod/T02.Mod.csproj
    Assert-Exit 'T02 mod build'
    foreach ($candidate in @('Arch','Friflo','Flecs.NET')) {
        foreach ($order in @('before','after')) {
            $result = @(& dotnet run --no-build -c Release --project experiments/T02.Ecs/T02.Ecs.csproj -- --mod $candidate $order experiments/T02.Mod/bin/Release/net10.0/T02.Mod.dll)
            Assert-Exit 'T02 mod probe'
            $result | Write-Output
            $json = @($result | Where-Object { $_ -like '{"candidate":*' } | ForEach-Object { $_ | ConvertFrom-Json })
            $expected = -not ($candidate -eq 'Friflo' -and $order -eq 'after')
            if ($json.Count -ne 1 -or $json[0].candidate -ne $candidate -or $json[0].order -ne $order -or $json[0].success -ne $expected) {
                throw "Unexpected mod probe: $candidate $order"
            }
        }
    }

    if ($GodotExe) {
        & dotnet build -c Debug experiments/T01.Runtime/ProbeGodot/ProbeGodot.csproj
        Assert-Exit 'Godot C# build'
        & $GodotExe --headless --path experiments/T01.Runtime/ProbeGodot --editor --import
        Assert-Exit 'Godot import'
        $godot = @(& $GodotExe --headless --path experiments/T01.Runtime/ProbeGodot --quit-after 600 -- --smoke)
        Assert-Exit 'Godot runtime'
        $godot | Write-Output
        Assert-Hashes $godot
    } else {
        Write-Output 'Godot runtime test skipped (no -GodotExe supplied).'
    }
    Write-Output 'Technical probe checks passed (requested hosts only).'
} finally {
    Pop-Location
}
