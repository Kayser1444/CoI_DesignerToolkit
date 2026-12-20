# Library dimensions and move controls

BDT owns the ordinary Library controls. The checks passed independently
and with ATD installed. See the [player guide](../../player/blueprint-library.md).
This work is independent of [placement tools](blueprint-placement.md).

## Contract

A player can install BDT alone and use both features in the Library.
The game continues to save, export, import and place ordinary blueprints
and folders. Their recipients need no BDT installation. Leave the Hub,
terrain formats and import routing alone. No new saved fields or runtime
dependency on another mod are needed.

## Implementation order

1. **Opt in and measure.** Include
   `external\CoI_AutoHelpers\src\CoI.AutoHelpers\BlueprintUI\**\*.cs`
   explicitly in [DesignerToolkit.csproj](../../../DesignerToolkit.csproj).
   Port ATD's `BlueprintBounds` into the BDT namespace. Measure transformed
   building extents, foundations, transport pivots, surfaces and decals
   before filters or overlap. Report unavailable geometry instead of a
   partial size. A flat surface has a valid zero height. Leave
   `BlueprintExport.GetBatchPlacementBounds` unchanged. Its batch spacing
   has different semantics and an existing regression test.
2. **Integrate the detail panel.** Adapt `ShowBuildingDimensions` to
   [BlueprintStats](../../../src/BDT.BlueprintStats.cs). Reuse its
   construction and operational cost ordering. Insert one Dimensions
   section before the description and refresh it on every selection.
   Keep the existing vertical cost tiles and Markdown controls. Use the
   saved blueprint for measurement even under simulated research.
3. **Integrate moves.** Port `ShowLibraryMoves` and `LibraryMoves` into
   a BDT library module. Follow [GameApiCompat](../../../src/BDT.GameApiCompat.cs)
   for game-specific access. On `BlueprintsLibraryTab.setDetailFor`,
   show one shared row below the description for an actual selection.
   Skip the root, Up tile and current-folder background. Refreshing
   research or selecting again must leave one row with current actions.
4. **Wire native operations.** Resolve the selected item's actual
   parent, including nested search results. Give the row the position
   and count within either folders or blueprints. For `TryReorderItem`,
   add the folder count for a blueprint, then add one when moving right
   because native insertion slots precede removal. Use `TryMoveFolder`
   or `TryMoveBlueprint` for the picker. On success use `NavigateToItem`
   to follow the same item. On failure report it without changing
   selection. Check that moves leave the recycle bin alone.
5. **Register and localize.** Use the existing BDT patch setup in
   [BDT.Mod.cs](../../../src/BDT.Mod.cs). Use `DesignerToolkit.*`
   strings from [BDT.Localization.cs](../../../src/BDT.Localization.cs)
   for the heading, tips, unavailable state, picker and move failure.
   Follow BDT's normal translation workflow. Preserve sentence case.

## Checks before combining the mods

- [x] Port the building geometry cases from `TerrainLibraryFixtures` to
  [Update43Contracts](../../../tools/Update43Contracts/README.md) and
  call them from its runner. Retain the existing
  [batch placement contract](../../../tools/Update43Contracts/BlueprintFolderPlacementContracts.cs).
- [x] Port the isolated native tab test from `CheckNativeBook` to a BDT
  Debug fixture. Disable serialization **before** reading the test
  library root. Use three same-name blueprints and nested folders. Check
  first, last and single-item arrows, both reorder directions, subtree
  moves, cancel, search, reselection and excluded navigation tiles.
- [x] Build Debug and Release with `-p:SkipModDeployment=true`. Run the
  contract runner against Debug. Check translated key parity with
  `pwsh -File tools/validate-config-and-localization.ps1` after syncing
  the locale files.
- [x] Test BDT alone first. Inspect Dimensions, costs and move icons
  at 80% scale. Switch between items and refresh research simulation.
  Load the same world with only the base game and its DLCs active.
  Import the single building and nested folder and place one from each.
- [x] Pair with ATD only after ATD removes its two Library patches.
  Check one row per selection and that one click moves exactly one
  position. Never run both implementations of the Library patches
  together. Keep the building tests runnable without ATD.

## Phase 3 verification

Run `bdt_library_fixture capture` in a visible, paused Debug game with
an unlocked farm and the book closed. The [fixture](../../../src/BDT.BlueprintLibraryFixture.cs)
uses a memory-only Library and temporary HUD state. It exercises the
research simulation refresh, skips folder persistence and logs the
directory containing the screenshot and two vanilla exports. Omit
`capture` for the checks alone. The fixture Library retains the initial
loading status because disk access is disabled.

On 2026-12-20 the BDT-only run on paused New Haven at tick 224779 passed
on game 0.8.9 b638. At 1920 × 1080 and 80% UI scale the four-way Move icon
and its button both measured 24 × 24 pixels. All 128,877 pixels in the
selected detail area (x 1145–1467, y 298–696) matched the phase 2
reference. Costs, Dimensions, description
and Markdown were visible. The example farm occupied 61 × 41 tiles and
spanned six levels. The game then reloaded the checkpoint with only the
base game and DLCs active. The native parser read both exports. Native
batch placement with normal validation placed one farm from each sample
in the disposable world. Neither player library changed.

## Phase 4 verification

On 2026-12-20 the Library fixture passed at 80% UI scale both before and
after exercising Terrain on the same paused checkpoint. The fixture
counts matching controls across assemblies so another consumer's copy
cannot escape detection. Each arrow moved the selection one position
among three same-name blueprints. The selected building had one Dimensions
section and one move row, both from BDT. The detail area matched the
BDT-only screenshot pixel for pixel after research refresh.
