$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$out = (Resolve-Path "$root/artifacts/wiki/0.18.0").Path
$mods = (Resolve-Path "$root/..").Path
$game = (Resolve-Path "$mods/..").Path
$exe = 'C:\Program Files (x86)\Steam\steamapps\common\Captain of Industry\Captain of Industry.exe'
$source = Join-Path $out 'DesignerToolkit'
$dest = Join-Path $game 'Misc\WikiExport'
$base = 'DesignerToolkit-0.18.0-wiki'
$run = Join-Path $out (Get-Date -Format 'yyyyMMdd-HHmmss')
$null = New-Item -ItemType Directory -Path $run
if ($root -ne "$env:APPDATA\Captain of Industry\Mods\DesignerToolkit" -or !(Test-Path -LiteralPath $exe)) {throw 'Expected BDT and game paths.'}
if (Get-Process 'Captain of Industry' -ErrorAction SilentlyContinue) {throw 'Another game is running.'}
if ((Get-Content -Raw "$source\manifest.json" | ConvertFrom-Json).version -ne '0.18.0') {throw 'Wrong wiki build'}
foreach ($file in 'config.json','0Harmony.dll') {
    if ((Get-FileHash -LiteralPath "$root\$file").Hash -ne (Get-FileHash -LiteralPath "$source\$file").Hash) {throw "Mismatch $file"}
}
$files = @('manifest.json','DesignerToolkit.dll') + @(Get-ChildItem "$source\translations" -Filter '*.json' -File | ForEach-Object {"translations\$($_.Name)"})
if ($files.Count -ne 11) {throw "Unexpected file list $files"}
$null = New-Item -ItemType Directory -Path "$run\original\translations" -Force
$hashes = @{}
foreach ($file in $files) {
    $hashes[$file] = (Get-FileHash -LiteralPath "$root\$file").Hash
    Copy-Item -LiteralPath "$root\$file" -Destination "$run\original\$file"
    if ((Get-FileHash -LiteralPath "$run\original\$file").Hash -ne $hashes[$file]) {throw "Backup mismatch $file"}
}
$peers = @(Get-ChildItem -LiteralPath $mods -Directory | Where-Object { $_.FullName -ne $root -and (Test-Path -LiteralPath "$($_.FullName)\manifest.json" -PathType Leaf) })
$marker = 'manifest.bdt-wiki-' + [guid]::NewGuid().ToString('N') + '.hold'
$otherHashes = @{}
foreach ($peer in $peers) {
    if ($peer.Parent.FullName -ne $mods -or ($peer.Attributes -band [IO.FileAttributes]::ReparsePoint)) {throw "Unexpected folder $peer"}
    $otherHashes[$peer.FullName] = (Get-FileHash -LiteralPath "$($peer.FullName)\manifest.json").Hash
}
@{marker=$marker; peers=$otherHashes; files=$hashes} | ConvertTo-Json | Set-Content "$run\restore.json"
foreach ($ext in 'zip','log.txt') {
    if (Test-Path -LiteralPath "$dest\$base.$ext") {Copy-Item -LiteralPath "$dest\$base.$ext" -Destination "$run\previous-$base.$ext"}
}
$proc = $null
$log = $null
$started = Get-Date
$arguments = '--flush-after-each-log --full-flush-logs --language en-US --launch-new-game --exec-command 1 "print_translation_errors" --exec-command 3 "export_wiki DesignerToolkit"'
$lock = $null
if (Test-Path -LiteralPath "$root\artifacts\regression\run.lock") {
    $lock = [IO.File]::Open("$root\artifacts\regression\run.lock", 'Open','ReadWrite','None')
}
try {
    foreach ($file in $files) {Copy-Item -LiteralPath "$source\$file" -Destination "$root\$file" -Force}
    try {
        foreach ($peer in $peers) { Rename-Item -LiteralPath "$($peer.FullName)\manifest.json" -NewName $marker }
        $proc = Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList $arguments -WindowStyle Hidden -PassThru
        @{processId=$proc.Id; gameExe=$exe; port=3073; startTimeUtcTicks=$proc.StartTime.ToUniversalTime().Ticks.ToString(); arguments=$arguments} | ConvertTo-Json | Set-Content "$run\session.json"
        Write-Output "Export session $($proc.Id) in $run"
        for ($i=0; $i -lt 100; ++$i) {
            Start-Sleep -Milliseconds 300
            if ($proc.HasExited) {throw 'Export process exited early'}
            $log = Get-ChildItem "$game\Logs" -File -Filter '*.log' | Where-Object CreationTime -ge $started | Sort-Object CreationTime -Descending | Select-Object -First 1
            if ($log -and (Select-String -LiteralPath $log.FullName -Pattern 'Found \d+ mods' -Quiet)) {break}
        }
    } finally {
        foreach ($peer in $peers) {
            if (Test-Path -LiteralPath "$($peer.FullName)\$marker") { Rename-Item -LiteralPath "$($peer.FullName)\$marker" -NewName 'manifest.json' -ErrorAction Continue }
        }
    }
    foreach ($peer in $peers) {
        if ((Get-FileHash -LiteralPath "$($peer.FullName)\manifest.json").Hash -ne $otherHashes[$peer.FullName]) {throw "Peer restoration mismatch $peer"}
    }
    Write-Output "Restored and verified $($peers.Count) other manifests."
    if (!$log -or !(Select-String -LiteralPath $log.FullName -Pattern 'Found 1 mods' -Quiet)) {throw 'Failed to isolate BDT'}
    Write-Output "Log: $($log.FullName)"
    $done = $false
    for ($i=0; $i -lt 245; ++$i) {
        if ($proc.HasExited) {throw 'Game exited during export'}
        $lines = Get-Content -LiteralPath $log.FullName -Tail 160
        if ($lines -match 'Done\. Wrote .*DesignerToolkit-0.18.0-wiki.zip') {$done=$true;break}
        if ($lines -match 'Check the wiki default for|[Ww]iki export failed|[Ee]xporting wiki failed|[Ee]xport failed:') {throw 'See export log for failure'}
        Start-Sleep -Seconds 2
    }
    if (!$done) {throw 'Timed out waiting for wiki bundle'}
    Start-Sleep -Seconds 2
    foreach ($ext in 'zip','log.txt') {
        $product = Get-Item -LiteralPath "$dest\$base.$ext"
        if ($product.LastWriteTime -lt $started) {throw "Stale file $ext"}
        Copy-Item -LiteralPath $product.FullName -Destination "$run\$base.$ext"
        Write-Output "$($product.Name) $($product.Length) bytes"
    }
} finally {
    try {
        if ($proc -and !$proc.HasExited) {
            & "$mods\CoI_KaysersWorkspace\tools\coi-game.ps1" -Action Stop -SessionDirectory $run -StopTimeoutSeconds 40
        }
    } finally {
        foreach ($file in $files) {
            Copy-Item -LiteralPath "$run\original\$file" -Destination "$root\$file" -Force -ErrorAction Continue
        }
        foreach ($file in $files) {
            if ((Get-FileHash -LiteralPath "$root\$file").Hash -ne $hashes[$file]) {throw "Check original $file"}
        }
        if ($lock) { $lock.Dispose() }
        Write-Output 'Verified restoration of the original BDT DLL, manifest and nine language files.'
        if ($log) {Copy-Item -LiteralPath $log.FullName -Destination "$run\game.log"}
    }
}
