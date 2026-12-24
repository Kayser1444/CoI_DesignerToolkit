# CoI Designer Toolkit
# Copyright (c) 2026 Kayser1444
# Licensed under the MIT License.
#
# Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
# related trademarks, code, and assets belong to MaFi Games. This repository is
# intended to contain only original mod code/configuration; if MaFi Games material
# is included by mistake, I intend to correct it promptly upon discovery or notice.
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [switch]$Package,
    [switch]$CheckPackage,
    [string]$CurrentManagedPath = ''
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/tools/bdt-package.ps1"
. "$PSScriptRoot/external/CoI_AutoHelpers/build/CoI.ReleasePackage.ps1"
$solution = Join-Path $PSScriptRoot 'DesignerToolkit.sln'
$manifestPath = Join-Path $PSScriptRoot 'manifest.json'

if ($CheckPackage) {
    if ($Package) { throw 'CheckPackage cannot publish a ZIP.' }
} elseif (-not $PSBoundParameters.ContainsKey('Package')) {
    $Package = $Configuration -eq 'Release'
}

function Get-VerifiedCandidate {
    if ($Package -and $Configuration -eq 'Release') {
        $check = @{}
        if ($CurrentManagedPath) { $check.ManagedPath = $CurrentManagedPath }
        $hash = & "$PSScriptRoot/tools/test-release.ps1" -Verify -PassThru @check
        if ($hash -isnot [string] -or $hash -notmatch '^[0-9a-f]{64}$') { throw 'No verified BDT candidate.' }
        return $hash
    }
}

$candidate = Get-VerifiedCandidate
Write-Host "Building DesignerToolkit ($Configuration)..."
$buildArguments = @('-c', $Configuration)
if ($CheckPackage) { $buildArguments += '-p:SkipModDeployment=true' }
if ($CurrentManagedPath) {
    $buildArguments += "-p:CaptainIndustryManagedPath=$CurrentManagedPath"
}
dotnet build $solution @buildArguments
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (-not ($Package -or $CheckPackage)) {
    Write-Host 'Build completed.'
    exit 0
}

$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
$stream = [IO.MemoryStream]::new()
try {
    Write-BdtArchive $stream $PSScriptRoot "$PSScriptRoot/bin/$Configuration/net48"
    if ($CheckPackage) {
        Write-Host 'Package check passed in memory. No release ZIP created.'
        return
    }
    if ((Get-VerifiedCandidate) -cne $candidate) { throw 'BDT candidate changed during packaging.' }
    Save-CoIReleasePackage $stream $PSScriptRoot $manifest.id $manifest.version $candidate
} finally { $stream.Dispose() }
