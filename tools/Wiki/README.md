# BDT wiki export

The export uses the 0.18.0 package, the recorded BDT and AutoHelpers revisions,
and the wiki API from Captain of Industry 0.8.9. Only the staged build contains
the provider. A normal build keeps its 0.8.8 compatibility. The script reads
factory values from the release declarations, including the modifier steps
for Nudge. It adds the device-specific Cloud default separately.

## Reproduce the bundle

1. Place the original `DesignerToolkit-0.18.0.zip` at the repository root.
   From this directory's repository root, run `python -B tools/Wiki/stage.py`
   with Python 3.10 or later. This checks the package hash and builds a temporary
   copy under `artifacts/wiki/0.18.0`. The copy skips the new-game pause and
   initial save, and installs Harmony patches only once across locale passes.
2. Close the game and finish other mod tests first. On the local Windows
   workspace run `pwsh -NoProfile -File tools/Wiki/export.ps1`. The launcher
   backs up the BDT DLL, manifest, translations and any same-version archive.
   It briefly renames neighboring mod manifests during discovery and verifies
   their restoration. Each run has its own recovery directory with the original
   files and hashes. If the launcher is interrupted, check that directory before
   starting another game. The game uses a fresh Captain world, as the Sandbox
   regression Baseline is ineligible for wiki export.
3. For a manual run, follow [the game guide](https://coigame.com/Modding/Wiki)
   with only the staged mod loaded and run `export_wiki DesignerToolkit`.
   Exit the game and restore the usual mods before continuing.
4. Run the following from the BDT root, substituting the recorded run path
   if needed.

```powershell
python -B tools/Wiki/verify.py "../../Misc/WikiExport/DesignerToolkit-0.18.0-wiki.zip" --preview
```

The check compares 35 feature pages, 43 settings, 22 native key bindings,
their links and every displayed value in all nine BDT languages. The game
uses English fallback for identical text and produces additional locale
files for the base game. The standalone preview uses the sibling
`AutoForestryDesignations/tools/WikiPreview` template at generation time.
Omit `--preview` to validate without that checkout.

Find the unchanged game ZIP, log and verification results under
`artifacts/wiki/0.18.0/verified`. Upload only the ZIP. Inspect the Hub import
preview before applying or publishing anything. The local preview shows
the exported data and cannot predict the final Hub layout.
