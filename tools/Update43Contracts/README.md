# Update 4.3 buffer contracts

Also checks the production radiation sampler against native build 626 tag
protection. Tagged ordinary holders sample zero; untagged radioactive inventory
still counts, and tags do not override an active IShieldedEntity contract. On
earlier 4.3 references, the same fixture verifies the missing-tag fallback.

Build DesignerToolkit in Debug first. This runner uses the actual game mixed
pile implementation and the private removal adapter from the compiled mod. It
creates isolated, unspawned entity fixtures; no game or save is opened.

```powershell
dotnet run --project tools/Update43Contracts -- '<game Managed directory>' '<absolute path to bin/Debug/net48/DesignerToolkit.dll>'
```

The [placement checks](PlacementContracts.cs) exercise the compiled mod's
classification, snap scoring, hysteresis and camera direction rules. See
[placement verification](../../docs/test/blueprint-placement.md) for the
paused-world fixture and remaining manual scenarios.

The [Library dimension checks](BlueprintDimensionContracts.cs) exercise
the compiled mod's saved geometry across all rotations and reflections,
foundations, stacked buildings, surfaces, decals and transport endpoints.
They run separately from the folder placement spacing test. For the
in-game controls and vanilla exports see the
[Library fixture](../../docs/dev/planned/blueprint-library.md#phase-3-verification).

The research simulation fixture checks Sandbox activation, alternate and
required prerequisites, newly shared unlocks, multi-tier downgrades, omitted
buildings, recipe and product filtering and world teardown.
The machine fixture uses different recipe IDs and batch sizes per tier. It
checks recipe order, locked source recipes, suppressed and locked destinations,
and stages without a match. Additional checks cover crop slots, the Crop
rotation prerequisite, truck groups, computing boosts, train fuel slots and
tier switching. They distinguish blueprint history from world copies and cuts,
check machine defaults without copied settings and verify that split or deferred
placements keep the restrictions in effect at the click. The original blueprint
and research stay unchanged.

The gesture fixture sends a right-button press and release to the research
handler without a context click. It checks suppression and restoration, left
clicks, mismatched buttons, pointers and tiles, and dragging. For a live check,
open the Sandbox research tree and right-click a completed technology twice.
The red badge should appear and then disappear. Repeat over a child icon and
pan the tree with the right button. A drag must leave the badges unchanged.
Check the **Suppress** and **Restore** buttons after each action. This live
check also tests Unity event routing, which the offline fixture cannot run.

Checks the construction indicator against native reservation buffers, including
a shared truck across two sections, mixed products, canceled deliveries and
pickup quantities that exceed the remaining materials.

Checks transport cleanup with native lifts, balancers, connectors, and sorters
at zero, one, and multiple port connections, and verifies the existing belt
selection rules and area boundaries.

Checks that completed belt sections survive cut filtering and that canceling
demolition cancels a queued replacement. Quick replace fixtures use native
transport trajectories to check both single-tile ends, middle cuts, gaps in
the footprint, mismatched shapes, reversed flow and port facing. They also cover
fully disconnected belts, independent cancellation and physical balancer port
priorities across all eight rotations and reflections. A cache-order check
requests the pending and normal plugs in both orders using the game’s
MultiIconSpec keys to catch tint leaking into ordinary belt placement.

Checks selected-member removal, retained unit order, removal scope limits,
plain products, transient-buffer transfer quantities and regular/quick removal
for zippers, lifts, mini-zippers and sorters. The quick-removal fixtures verify
that returned products match the remaining inventory and pending input is empty.

On builds with the b624 mini-zipper reserve, also checks complete inventory and
order snapshots, reserve-sensitive display hashes, selective removal limits and
unit order, cached totals, quick-removal conservation/idempotence, and promotion
of a retained reserve when removal empties its input slot. Plain piles are tested
as well as mixed members. On b622 the reserve cases are skipped explicitly and
the input-only mini-zipper contracts still run.

To check an alternate 0.8.8 assembly set, build the mod against that set first
and pass `-p:ManagedPath='<alternate Managed directory>'` to this runner as well
as its runtime Managed argument. A pre-4.3 build requires the separate legacy
implementation and binary-reference checks; this runner uses mixed-pile APIs.
