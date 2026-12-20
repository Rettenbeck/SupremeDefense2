param([ValidateSet("Debug", "Release")][string]$Configuration = "Release")
$ErrorActionPreference = "Stop"
Push-Location (Join-Path $PSScriptRoot "..")
try {
    & (Join-Path $PSScriptRoot "build.ps1") -Configuration $Configuration
    $reportDir = Join-Path (Get-Location) "artifacts/foundation-tests"
    New-Item -ItemType Directory -Force $reportDir | Out-Null
    $report = Join-Path $reportDir "foundation-$Configuration.xml"
    if (Test-Path $report) { Remove-Item -LiteralPath $report }
    dotnet "tests/SD2.Tests/bin/$Configuration/net10.0/SD2.Tests.dll" -noColor -failSkips -result-xml $report
    if ($LASTEXITCODE -ne 0) { throw "Tests failed ($LASTEXITCODE)" }
    [xml]$result = Get-Content -Raw $report
    if (-not $result.assemblies.assembly -or [int]$result.assemblies.assembly.total -le 0 -or
        [int]$result.assemblies.assembly.failed -ne 0 -or [int]$result.assemblies.assembly.skipped -ne 0 -or
        [int]$result.assemblies.assembly.errors -ne 0 -or [int]$result.assemblies.assembly.'not-run' -ne 0) {
        throw "No tests ran, or the test report contains unsuccessful tests."
    }
} finally { Pop-Location }
