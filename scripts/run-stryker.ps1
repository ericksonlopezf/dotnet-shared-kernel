# Copyright (c) Erickson Lopez. MIT License.
<#
.SYNOPSIS
    Runs Stryker.NET mutation testing locally across all or selected ecosystem packages.
.DESCRIPTION
    Executes Stryker with package-specific configuration files and designated output directories.
.PARAMETER Package
    Target package to mutate (default: "All"). Accepts any package key or "All".
.PARAMETER MutationLevel
    Mutation level to run (Basic, Standard, Advanced). Default is Standard.
#>

[CmdletBinding()]
param (
    [string]$Package = "All",
    [ValidateSet("Basic", "Standard", "Advanced")]
    [string]$MutationLevel = "Standard"
)

$ErrorActionPreference = "Stop"

$packages = [ordered]@{
    "Core"                = @{ config = "stryker-config.json"; output = "StrykerOutput/core"; testDir = "tests/EricksonLopez.SharedKernel.UnitTests" }
    "Persistence"         = @{ config = "stryker-persistence-config.json"; output = "StrykerOutput/persistence"; testDir = "tests/EricksonLopez.SharedKernel.UnitTests" }
    "EntityFrameworkCore" = @{ config = "stryker-efcore-config.json"; output = "StrykerOutput/efcore"; testDir = "tests/EricksonLopez.SharedKernel.EntityFrameworkCore.Tests" }
    "Dapper"              = @{ config = "stryker-dapper-config.json"; output = "StrykerOutput/dapper"; testDir = "tests/EricksonLopez.SharedKernel.Dapper.Tests" }
    "Json"                = @{ config = "stryker-json-config.json"; output = "StrykerOutput/json"; testDir = "tests/EricksonLopez.SharedKernel.Json.Tests" }
    "SourceGenerators"    = @{ config = "stryker-sourcegen-config.json"; output = "StrykerOutput/sourcegen"; testDir = "tests/EricksonLopez.SharedKernel.SourceGenerators.Tests" }
    "OpenTelemetry"       = @{ config = "stryker-otel-config.json"; output = "StrykerOutput/otel"; testDir = "tests/EricksonLopez.SharedKernel.OpenTelemetry.Tests" }
    "Testing"             = @{ config = "stryker-testing-config.json"; output = "StrykerOutput/testing"; testDir = "tests/EricksonLopez.SharedKernel.Testing.Tests" }
}

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
Set-Location $repoRoot

$targets = @()
if ($Package -eq "All") {
    $targets = $packages.Keys
} elseif ($packages.Contains($Package)) {
    $targets = @($Package)
} else {
    Write-Error "Unknown package '$Package'. Available options: $($packages.Keys -join ', '), All"
    exit 1
}

Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "  STRYKER.NET LOCAL MUTATION TESTING RUNNER       " -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "Target Packages: $($targets -join ', ')"
Write-Host "Mutation Level : $MutationLevel`n"

$prevStrykerEnv = $env:STRYKER_MUTATION_RUN
$env:STRYKER_MUTATION_RUN = "true"

dotnet tool restore 2>$null | Out-Null

$failed = $false

try {
    foreach ($t in $targets) {
        $entry = $packages[$t]
        $configPath = Join-Path $repoRoot $entry.config
        $outputDir = Join-Path $repoRoot $entry.output
        $testDir = Join-Path $repoRoot $entry.testDir

        if (-not (Test-Path $configPath)) {
            Write-Warning "Configuration file '$($entry.config)' not found. Skipping $t."
            continue
        }

        Write-Host "Running Stryker for $t ($($entry.config))..." -ForegroundColor Yellow
        Push-Location $testDir
        try {
            dotnet tool run dotnet-stryker --config-file $configPath --mutation-level $MutationLevel --output $outputDir
            $strykerExit = $LASTEXITCODE
        } finally {
            Pop-Location
        }

        if ($strykerExit -ne 0) {
            Write-Host "[FAIL] Stryker failed or fell below break threshold for $t" -ForegroundColor Red
            $failed = $true
        } else {
            Write-Host "[OK] $t passed Stryker mutation testing." -ForegroundColor Green
        }
    }
} finally {
    $env:STRYKER_MUTATION_RUN = $prevStrykerEnv
    Set-Location $repoRoot
}

if ($failed) {
    Write-Host "`nOne or more packages failed the mutation quality gate." -ForegroundColor Red
    exit 1
}

Write-Host "`nAll tested packages passed the Stryker mutation quality gate!" -ForegroundColor Green
exit 0
