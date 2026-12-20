# Undo hook contracts

Installs each of BDT's four undo hook groups against the actual game assemblies.
Calls Harmony's class processor directly so the production error handler cannot
hide a missing target. This reproduced Update 4.3's added `keepPendingRefund`
argument on `ConstructionManager.StartDeconstruction` before the fix.

Run from the mod root:

```powershell
dotnet run --project tools/UndoPatchContracts -- . 'C:\Program Files (x86)\Steam\steamapps\common\Captain of Industry\Captain of Industry_Data\Managed'
```

To check an isolated build, replace the first argument after `--` with
`bin/Release/net48` or `bin/Debug/net48`.

The fixture uses .NET 8 so Harmony can read method bodies that reference
default interface methods in 0.8.9. It checks the version of the candidate's
Harmony assembly and loads the corresponding .NET 8 build for this process.
The game still uses the .NET Framework build bundled with BDT.

All four hook groups must install. The fixture removes its patches before
exit. It runs outside the game and does not execute an undo operation.
