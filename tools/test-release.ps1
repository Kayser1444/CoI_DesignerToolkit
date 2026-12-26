#Requires -Version 7.2
<#
.SYNOPSIS
Build and exercise DesignerToolkit. Only the full run starts CoI and temporarily deploys DLLs.
#>
[CmdletBinding(DefaultParameterSetName='Full')]
param(
    [Parameter(ParameterSetName='Verify', Mandatory)]
    [switch]$Verify,
    [Parameter(ParameterSetName='Verify')]
    [switch]$PassThru,
    [Parameter(ParameterSetName='Verify')]
    [ValidateNotNullOrEmpty()][string]$ZipPath,
    [Parameter(ParameterSetName='Offline')]
    [switch]$Offline,
    [Parameter(ParameterSetName='Full')]
    [ValidateSet('en-US','sv-SE')][string]$Language = 'en-US',
    [ValidateRange(30,600)][int]$TimeoutSeconds = 180,
    [string]$ManagedPath = $env:CAPTAIN_INDUSTRY_MANAGED_PATH
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (!$ManagedPath) {
    $ManagedPath = 'C:\Program Files (x86)\Steam\steamapps\common\Captain of Industry\Captain of Industry_Data\Managed'
}
$root = Split-Path -Parent $PSScriptRoot
$controller = Join-Path $root '../CoI_KaysersWorkspace/tools/coi-game.ps1'
$baseline = 'BDT reference game/Baseline'
$save = Join-Path $env:APPDATA "Captain of Industry/Saves/$baseline.save"
$expected = '2AF47402160486731D4637B28955C4995281093A0B8AE63F364D81F390E7AAA4'
$artifacts = Join-Path $root 'artifacts/regression'
. "$PSScriptRoot/bdt-package.ps1"
. "$root/external/CoI_AutoHelpers/build/CoI.ReleasePackage.ps1"
$latest = Join-Path $artifacts 'latest.json'
$instructions = 'Run pwsh -NoProfile -File ./tools/test-release.ps1 and review docs/test/gameplay-regression.md.'
$expectedGroups = @('library','blueprints','normalize','research','installation','ruler','placement',
    'transports','height','markers','layout','zoom','environment','pillars','undo','cut','fluid','replace','cleanup')
$minimumChecks = [ordered]@{ Update43Contracts = 27; UndoPatchContracts = 4; GroundwaterContracts = 1; EnergyContracts = 9 }
$expectedStages = @('Preflight','Debug build','Release build and test isolation','Localization') +
    @($minimumChecks.Keys) + @('Release contracts','Package contents','Live Baseline','Close and restore','Game log')
$passPattern = '^(PASS:|Placement contracts passed|Pipe directions passed)'

function Get-CandidateHash {
    # Git HEAD, the private changelog status and timestamped build outputs change during release preparation.
    $ah = "$root/external/CoI_AutoHelpers"
    $files = @(
        Get-Item -LiteralPath "$root/DesignerToolkit.sln","$root/DesignerToolkit.csproj","$root/build.ps1",
            "$PSScriptRoot/test-release.ps1","$PSScriptRoot/bdt-package.ps1","$PSScriptRoot/validate-config-and-localization.ps1"
        Get-Item -LiteralPath @((Get-BdtPackageFiles $root).Values)
        Get-ChildItem -LiteralPath "$root/src","$PSScriptRoot/Regression" -File -Recurse -Filter '*.cs'
        foreach ($project in $minimumChecks.Keys) {
            Get-ChildItem "$PSScriptRoot/$project/*" -File -Include '*.cs','*.csproj'
        }
        Get-Item -LiteralPath "$ah/build/CoI.ReleasePackage.ps1"
        Get-ChildItem -LiteralPath "$ah/build" -File -Filter '*.targets'
        foreach ($part in 'BlueprintUI','Compatibility','Console','InputControl','Logging','Persistence',
            'Preferences','Runtime','Settings','SteamCloud','VanillaAttachments') {
            Get-ChildItem -LiteralPath "$ah/src/CoI.AutoHelpers/$part" -Recurse -File -Filter '*.cs'
        }
        Get-Item -LiteralPath $controller,"$root/../CoI_KaysersWorkspace/tools/coi-game-readiness.ps1"
        Get-ChildItem "$ManagedPath/*" -File -Include 'Mafi*.dll','UnityEngine*.dll','Facepunch.Steamworks.Win64.dll'
    )
    $lines = foreach ($file in $files | Sort-Object FullName) {
        "$([IO.Path]::GetRelativePath($root, $file.FullName)) $((Get-FileHash -LiteralPath $file.FullName).Hash)"
    }
    $stream = [IO.MemoryStream]::new([Text.Encoding]::UTF8.GetBytes(($lines -join "`n")))
    try { (Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
}

function Assert-ReleaseReport($result) {
    if ($result.result -cne 'PASS' -or $result.offlineOnly -ne $false -or $result.errors.Count -or
        ($result.stages.name -join ',') -cne ($expectedStages -join ',') -or
        @($result.stages | Where-Object result -CNE 'PASS').Count -or
        ($result.live -join ',') -cne ($expectedGroups -join ',') -or !$result.restored -or
        $result.saveHash -ne $expected -or $result.module -ne $result.debug.module -or
        $result.release.fixtures.Count -ne 0 -or $result.groups.check -cnotmatch $passPattern) {
        throw "BDT needs a complete, passing offline and live report. $instructions"
    }
    foreach ($project in $minimumChecks.Keys) {
        $checks = @($result.groups | Where-Object stage -CEQ $project)
        if ($checks.Count -lt $minimumChecks[$project]) { throw "Incomplete $project results. $instructions" }
    }
    $debugChecks = @($result.groups | Where-Object { $_.stage -in 'Update43Contracts','UndoPatchContracts' })
    $releaseChecks = @($result.groups | Where-Object stage -CEQ 'Release contracts')
    if (($releaseChecks.check -join "`n") -cne ($debugChecks.check -join "`n")) {
        throw "Release checks differ from Debug. $instructions"
    }
    $version = (Get-Content -Raw -LiteralPath "$root/manifest.json" | ConvertFrom-Json).version
    if ($result.version -cne $version -or $result.candidate -ne (Get-CandidateHash)) {
        throw "BDT or its regression inputs changed since testing. $instructions"
    }
}

if ($Verify) {
    if (!(Test-Path -LiteralPath $latest -PathType Leaf)) { throw "Missing BDT regression report. $instructions" }
    $result = Get-Content -Raw -LiteralPath $latest | ConvertFrom-Json
    if (!$result.PSObject.Properties['candidate']) { throw "BDT report has no candidate fingerprint. $instructions" }
    Assert-ReleaseReport $result
    if ($ZipPath) { Assert-CoIReleasePackage $root $result.candidate $ZipPath }
    if ($PassThru) { $result.candidate }
    Write-Host "Verified BDT $($result.version) regression results from $($result.run)."
    return
}

$run = Join-Path $artifacts ((Get-Date -Format 'yyyyMMdd-HHmmss-fff') + "-$PID")
$session = Join-Path $run 'session'
$clock = [Diagnostics.Stopwatch]::StartNew()
$report = [ordered]@{
    result = 'RUNNING'; offlineOnly = [bool]$Offline; run = $run; started = (Get-Date -Format o)
    stages = @(); groups = @(); errors = @()
}

function Write-Report {
    $report.elapsedSeconds = [Math]::Round($clock.Elapsed.TotalSeconds, 2)
    $json = $report | ConvertTo-Json -Depth 9
    $json | Set-Content -LiteralPath "$run/report.json" -Encoding utf8
    $name = if ($Offline) { 'latest-offline.json' } else { 'latest.json' }
    $json | Set-Content -LiteralPath "$artifacts/$name" -Encoding utf8
}

function Invoke-Stage([string]$Name, [scriptblock]$RunCheck) {
    $stage = [ordered]@{ name = $Name; result = 'FAIL' }
    $timer = [Diagnostics.Stopwatch]::StartNew()
    Write-Host "Running $Name"
    try {
        & $RunCheck
        $stage.result = 'PASS'
    } catch {
        $stage.error = $_.Exception.Message
        throw
    } finally {
        $stage.seconds = [Math]::Round($timer.Elapsed.TotalSeconds, 2)
        $report.stages += $stage
        Write-Host "$($stage.result) $Name ($($stage.seconds)s)"
        Write-Report
    }
}

function Invoke-Dotnet([string[]]$Arguments) {
    $output = @(& dotnet @Arguments 2>&1)
    $output | Add-Content -LiteralPath "$run/offline.log" -Encoding utf8
    if ($LASTEXITCODE -ne 0) { throw "dotnet $Arguments failed`n$($output -join "`n")" }
    if ($Arguments[0] -ne 'build') {
        $projectName = [IO.Path]::GetFileNameWithoutExtension($Arguments[0])
        $minimum = $minimumChecks[$projectName]
        $lines = @($output | ForEach-Object { "$_" })
        $checks = @($lines -cmatch $passPattern)
        if (!$minimum -or $checks.Count -lt $minimum -or $lines -match '^(FAIL|SKIP|REVIEW)') {
            throw "Incomplete $projectName results ($($checks.Count) passes, expected at least $minimum). See $run/offline.log"
        }
        $report.groups += @($checks | ForEach-Object { [ordered]@{ stage = $stage.name; check = $_ } })
    }
}

function Assert-Idle {
    if (Get-Process -Name 'Captain of Industry' -ErrorAction SilentlyContinue) {
        throw 'Close your Captain of Industry session before running live checks.'
    }
}

function Assert-Baseline {
    $hash = (Get-FileHash -LiteralPath $save).Hash
    if ($hash -ne $expected) { throw "Unexpected Baseline.save SHA-256: $hash" }
    $report.baseline = $baseline
    $report.saveHash = $hash
}

function Get-AssemblyInfo([string]$Path) {
    $stream = [IO.File]::OpenRead($Path)
    try {
        $reader = [System.Reflection.PortableExecutable.PEReader]::new($stream)
        try {
            $meta = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($reader)
            $fixtures = foreach ($handle in $meta.TypeDefinitions) {
                $name = $meta.GetString($meta.GetTypeDefinition($handle).Name)
                if ($name -in 'RegressionFixture','BlueprintLibraryFixture','Fixture') { $name }
            }
            return [ordered]@{
                module = $meta.GetGuid($meta.GetModuleDefinition().Mvid).ToString()
                fixtures = @($fixtures)
            }
        } finally { $reader.Dispose() }
    } finally { $stream.Dispose() }
}

function Test-Live {
    $dll = Join-Path $root 'DesignerToolkit.dll'
    $report.module = (Get-AssemblyInfo $dll).module
    if ($report.module -ne $report.debug.module) { throw 'Deployed DLL differs from test build' }
    $report.language = $Language
    $gameExe = Join-Path (Split-Path (Split-Path $ManagedPath -Parent) -Parent) 'Captain of Industry.exe'
    $ready = & $controller -Action Start -SessionDirectory $session -GameExe $gameExe -LoadSave $baseline `
        -Language $Language -ReadyTimeoutSeconds $TimeoutSeconds | ConvertFrom-Json
    $report.game = $ready.game
    $report.log = $ready.log
    $report.processId = $ready.processId
    if (!$ready.ready -or !$ready.game.isPaused -or $ready.game.tick -ne 2 -or
        $ready.game.gameId -ne '2597114495466847887') { throw 'Wrong world, tick or pause state' }
    $deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    while (!(Select-String -LiteralPath $ready.log -SimpleMatch 'Game was initialized in' -Quiet)) {
        if ([DateTime]::UtcNow -gt $deadline) { throw 'Renderer initialization timed out' }
        Start-Sleep -Milliseconds 250
    }
    $version = (Get-Content "$root/manifest.json" -Raw | ConvertFrom-Json).version
    $report.version = $version
    foreach ($marker in "Loading save file 'Baseline'", "[BDT] Blueprint Designer's Toolkit v$version | dll:",
        "[BDT] Localization: native mod translations, culture='$Language'") {
        if (!(Select-String -LiteralPath $ready.log -SimpleMatch $marker -Quiet)) { throw "Log missing $marker" }
    }
    $report.banner = (Select-String -LiteralPath $ready.log -SimpleMatch "[BDT] Blueprint Designer's Toolkit v$version" |
        Select-Object -First 1).Line
    $routes = Invoke-RestMethod "$($ready.api)/routes" -TimeoutSec 5
    $commands = Invoke-RestMethod "$($ready.api)/commands?filter=GameConsoleCmd" -TimeoutSec 5
    if ('/command' -notin $routes.path -or 'GameConsoleCmd' -notin $commands.type) { throw 'No console command API' }
    $null = & $controller -Action Command -SessionDirectory $session -CommandType GameConsoleCmd `
        -CommandArgsJson '{"command":"bdt_regression"}'
    $report.live = @()
    $deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    do {
        $lines = @(Get-Content -LiteralPath $ready.log)
        $results = @($lines | Where-Object { $_ -match '\[BDT\.Regression\] ' } |
            ForEach-Object { $_ -replace '^.*?\[BDT\.Regression\] ', '' })
        $report.live = @($results -match '^PASS ' -replace '^PASS ', '')
        if ($results -match '^FAIL ') { throw (($results -match '^FAIL ') -join '; ') }
        if ($results -contains 'COMPLETE') { break }
        if ([DateTime]::UtcNow -gt $deadline -or !(Get-Process -Id $ready.processId -ErrorAction SilentlyContinue)) {
            throw "Test timed out or game exited. Last messages: $($results | Select-Object -Last 3)"
        }
        Start-Sleep -Milliseconds 250
    } while ($true)
    if ("MODULE $($report.module)" -notin $results) { throw 'Unexpected BDT assembly loaded' }
    if (($report.live -join ',') -cne ($expectedGroups -join ',')) {
        throw "Unexpected or missing live results: $($report.live)"
    }
    $after = & $controller -Action Status -SessionDirectory $session | ConvertFrom-Json
    if (!$after.game.isPaused -or $after.game.tick -ne 2 -or $after.game.sessionId -ne $ready.game.sessionId) {
        throw 'Test advanced the clock or changed the session'
    }
}

function Invoke-GameChecks {
    $backups = @{}
    try {
        Invoke-Stage 'Live Baseline' {
            Assert-Idle
            Assert-Baseline
            foreach ($file in 'DesignerToolkit.dll','0Harmony.dll') {
                $target = Join-Path $root $file
                $backup = Join-Path $run $file
                if (Test-Path -LiteralPath $target) {
                    [IO.File]::Copy($target, $backup)
                    $backups[$target] = (Get-FileHash -LiteralPath $backup).Hash
                } else { $backups[$target] = $null }
                [IO.File]::Copy((Join-Path $debug $file), $target, $true)
            }
            Test-Live
        }
    } finally {
        Invoke-Stage 'Close and restore' {
            if (Test-Path -LiteralPath "$session/session.json") {
                $stopped = & $controller -Action Stop -SessionDirectory $session | ConvertFrom-Json
                if (!$stopped.stopped) { throw 'Unable to stop our managed test session' }
                # Windows can enumerate an exited Unity PID by name briefly after WaitForExit.
                $until = [DateTime]::UtcNow.AddSeconds(10)
                while ([DateTime]::UtcNow -lt $until -and
                    (Get-Process -Name 'Captain of Industry' -ErrorAction SilentlyContinue |
                        Where-Object Id -eq $stopped.processId)) { Start-Sleep -Milliseconds 200 }
            }
            Assert-Idle
            foreach ($target in $backups.Keys) {
                if ($backups[$target]) {
                    $backup = Join-Path $run (Split-Path $target -Leaf)
                    [IO.File]::Copy($backup, $target, $true)
                    if ((Get-FileHash -LiteralPath $target).Hash -ne $backups[$target]) { throw "Restore failed: $target" }
                } else {
                    Remove-Item -LiteralPath $target
                }
            }
            $report.restored = $true
            $report.originalDlls = $backups
            Assert-Baseline
        }
        if ($report.Contains('log')) {
            Invoke-Stage 'Game log' {
                $issues = @(Select-String -LiteralPath $report.log -Pattern '^E |^F |^W .*\[BDT[.\]]|^(?!.*\[BDT\.Regression\] FAIL ).*Exception: |Game saved to ' |
                    ForEach-Object { $_.Line })
                if ($issues.Count) {
                    $report.logIssues = $issues
                    throw "Review game log: $($issues | Select-Object -First 2)"
                }
            }
        }
    }
}

$null = New-Item -ItemType Directory -Path $run -Force
$debug = Join-Path $root 'bin/Regression'
# Both tasks use the same build outputs. Never interleave deployments or overwrite another run's report.
$lock = [IO.File]::Open("$artifacts/run.lock", 'OpenOrCreate', 'Write', 'None')
Push-Location $root
try {
    Write-Report
    Invoke-Stage 'Preflight' {
        if (!$Offline) {
            Assert-Idle
            Assert-Baseline
            if (!(Test-Path -LiteralPath $controller)) { throw "Cannot find $controller" }
            $report.candidate = Get-CandidateHash
        }
        if (!(Test-Path -LiteralPath "$ManagedPath/Mafi.Core.dll")) { throw "Game libraries missing from $ManagedPath" }
    }
    Invoke-Stage 'Debug build' {
        Invoke-Dotnet @('build','DesignerToolkit.sln','-c','Debug','--nologo','-v:q','-p:SkipModDeployment=true',
            '-p:BdtRegression=true','-p:OutputPath=bin/Regression/',"-p:CaptainIndustryManagedPath=$ManagedPath")
    }
    Invoke-Stage 'Release build and test isolation' {
        Invoke-Dotnet @('build','DesignerToolkit.sln','-c','Release','--nologo','-v:q','-p:SkipModDeployment=true',
            "-p:CaptainIndustryManagedPath=$ManagedPath")
        $report.debug = Get-AssemblyInfo "$debug/DesignerToolkit.dll"
        $report.release = Get-AssemblyInfo "$root/bin/Release/net48/DesignerToolkit.dll"
        if ('RegressionFixture' -notin $report.debug.fixtures -or $report.release.fixtures.Count -ne 0) {
            throw 'Unexpected test code in Release or missing regression fixture in Debug'
        }
    }
    Invoke-Stage 'Localization' { & "$PSScriptRoot/validate-config-and-localization.ps1" }
    foreach ($project in $minimumChecks.Keys) {
        Invoke-Stage $project {
            $projectDir = Join-Path $PSScriptRoot $project
            Invoke-Dotnet @('build',"$projectDir/$project.csproj",'-c','Debug','--nologo','-v:q',"-p:ManagedPath=$ManagedPath")
            $runner = "$projectDir/bin/Debug/net8.0/$project.dll"
            switch ($project) {
                Update43Contracts { Invoke-Dotnet @($runner,$ManagedPath,"$debug/DesignerToolkit.dll") }
                UndoPatchContracts { Invoke-Dotnet @($runner,$debug,$ManagedPath) }
                GroundwaterContracts { Invoke-Dotnet @($runner,$ManagedPath) }
                EnergyContracts { Invoke-Dotnet @($runner) }
            }
        }
    }
    Invoke-Stage 'Release contracts' {
        $release = Join-Path $root 'bin/Release/net48'
        Invoke-Dotnet @("$PSScriptRoot/Update43Contracts/bin/Debug/net8.0/Update43Contracts.dll",
            $ManagedPath,"$release/DesignerToolkit.dll")
        Invoke-Dotnet @("$PSScriptRoot/UndoPatchContracts/bin/Debug/net8.0/UndoPatchContracts.dll",$release,$ManagedPath)
    }
    Invoke-Stage 'Package contents' {
        $stream = [IO.MemoryStream]::new()
        try { Write-BdtArchive $stream $root "$root/bin/Release/net48" } finally { $stream.Dispose() }
    }
    if (!$Offline) { Invoke-GameChecks }
    $report.result = 'PASS'
    if (!$Offline) { Assert-ReleaseReport $report }
} catch {
    $report.result = 'FAIL'
    $report.errors += $_.Exception.Message
    throw
} finally {
    Pop-Location
    try {
        Write-Report
        $counts = "$($report.groups.Count) offline results"
        if ($report.Contains('live')) { $counts += ", $($report.live.Count) live groups" }
        Write-Host "$($report.result) in $($report.elapsedSeconds)s ($counts). Report: $run/report.json"
    } finally { $lock.Dispose() }
}
