# Copyright (c) 2026 Kayser1444. Licensed under the MIT License.
# Shared by the regression suite and build.ps1. The checks never need to publish a ZIP.
function Get-BdtPackageFiles([string]$Root) {
    $files = [ordered]@{}
    foreach ($name in 'manifest.json','config.json','changelog.txt','thumbnail.png','LICENSE') {
        $files[$name] = Join-Path $Root $name
    }
    foreach ($item in Get-ChildItem -LiteralPath "$Root/translations" -File -Filter '*.json') {
        if (!$item.Name.StartsWith('.') -and $item.Name -notin 'source.json','template.json') {
            $files["translations/$($item.Name)"] = $item.FullName
        }
    }
    return $files
}

function Write-BdtArchive([IO.Stream]$Stream, [string]$Root, [string]$BinaryDirectory) {
    $files = Get-BdtPackageFiles $Root
    $manifest = Get-Content -Raw -LiteralPath $files['manifest.json'] | ConvertFrom-Json
    if ($manifest.id -cne 'DesignerToolkit' -or !$manifest.version -or
        ($manifest.primary_dlls -join ',') -cne '0Harmony.dll,DesignerToolkit.dll') {
        throw 'Unexpected BDT package identity or DLL load order.'
    }
    foreach ($name in $manifest.primary_dlls) { $files[$name] = Join-Path $BinaryDirectory $name }
    $zip = [IO.Compression.ZipArchive]::new($Stream, 'Create', $true)
    try {
        foreach ($name in $files.Keys) {
            # Explicit forward slashes keep entries portable across platforms.
            $entry = $zip.CreateEntry("DesignerToolkit/$name", 'Optimal')
            $destination = $entry.Open()
            try {
                $source = [IO.File]::OpenRead($files[$name])
                try { $source.CopyTo($destination) } finally { $source.Dispose() }
            } finally { $destination.Dispose() }
        }
    } finally { $zip.Dispose() }

    $Stream.Position = 0
    $zip = [IO.Compression.ZipArchive]::new($Stream, 'Read', $true)
    try {
        if ($zip.Entries.Count -ne $files.Count) { throw 'Unexpected ZIP entry count.' }
        foreach ($name in $files.Keys) {
            $entry = $zip.GetEntry("DesignerToolkit/$name")
            if (!$entry) { throw "Missing or non-portable ZIP entry: $name" }
            $data = $entry.Open()
            try { $actual = (Get-FileHash -InputStream $data).Hash } finally { $data.Dispose() }
            if ($actual -ne (Get-FileHash -LiteralPath $files[$name]).Hash) {
                throw "ZIP entry differs from its build input: $name"
            }
        }
        Write-Host "Verified $($files.Count) BDT ZIP entries against their build inputs."
    } finally { $zip.Dispose() }
    $Stream.Position = 0
}
