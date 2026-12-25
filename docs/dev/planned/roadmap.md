# Roadmap

Planned and candidate improvements for Blueprint Designer's Toolkit.

## Quality of life backlog

Small improvements for normal play from the [CoI suggestions forum](https://coigame.com/Forum/Suggestions). No release assigned.

### Selected

- [x] **Belt and pipe direction markings.** [Extra direction markers](../../../README.md#pipe-and-loose-belt-direction-markings) adds chevrons to pipes I–IV and loose belts I–III. The default covers previews and unfinished sections. Flat belts keep their original markings. [Original request](https://coigame.com/Topic/9846/Make-direction-markings-on-belts-pipes-more-visible-especial) · [Section ends](https://coigame.com/Topic/10154/See-directions-clearly-on-planned-conveyours-and-pipes)
- [x] **[Interactive ruler](../../../README.md#ruler).** Measure between tile centres at any angle. Show X and Y offsets, horizontal distance, inclusive footprint and three midpoints. Keep one editable guide visible while building. [Original request](https://coigame.com/Topic/11577/In-Game-Ruler-Tool) · [Counting tiles](https://coigame.com/Topic/10839/Counting-tiles-tool)
- [ ] **Balancer and lift elevation.** Use the same height reference as belts and pipes. Show one level on a balancer and both ports on a lift, such as **In +4 → Out +1**. Check labels after reversing flow. [Original request](https://coigame.com/Topic/11399/Show-balancer-and-lift-elevation) · [Both lift ports](https://coigame.com/Topic/11238/Add-height-indication-for-the-balancers#post-23899)

### Under consideration

- [ ] **Count copies during drag placement.** Show **5 copies · 15 buildings** beside the construction cost for five previews of a three-building blueprint. Count the original once. Check rows and grids against `DragPlacementHelper.m_lastStampPositions`. Decide how to report skipped buildings. [Original request](https://coigame.com/Topic/12714/Show-instancebuilding-count-when-dragging-to-build)
- [ ] **Jump to either end of a belt or pipe.** Feasible for the selected transport based on CoI 0.8.9 source. Add **Go to input** and **Go to output** to the inspector. Use flow labels so rotating the camera never swaps the actions. [Original request and reply](https://coigame.com/Topic/11180/Jump-to-Conveyer-ends)

  [BDT already extends the inspector](../../../src/BDT.ThroughputInspectorPatches.cs). Read the current entity’s `Transport.StartPosition` (input) or `EndPosition` (output) on click, then [pan the camera](../../../src/BDT.PlacementSummary.cs) with `CameraController.PanTo`. Reversal changes the endpoints. Skip destroyed selections. Tracing through junctions to the next machine is a [separate request](https://coigame.com/Topic/12703/Jump-to-next-factory-or-device).

  Verify in game with a long winding belt, a reversed pipe and a buried endpoint. Panning centres the map on X/Y, so check whether a brief marker or height label is needed to identify the right layer. Keep the inspector open for the return jump.

### Low priority

- [ ] **Preview area demolition.** Show live counts by type so buried pipes and retaining walls stand out. Use `AreaRemovalHandler` to distinguish partial cuts from whole transports. Start with a read-only summary given mixed feedback on mandatory confirmation. [Original request](https://coigame.com/Topic/10930/Display-of-What-your-deleting-and-How-many.) · [Confirmation discussion](https://coigame.com/Topic/9346/When-highlighting-items-with-the-bulldoze-function-prompt-Ar)

### Needs review

- [ ] **Reveal a blueprint search result in its Library folder.** Two results named “Smelter” may live in different folders. Showing **Steel → Early game** would disambiguate them. **Show in folder** would clear the search, open the parent and select the blueprint beside its siblings. Decide whether to offer the path, the action or both. [Original request](https://coigame.com/Topic/11593/Show-path-to-blueprint-search-results) · [Related UI suggestion](https://coigame.com/Topic/17924/Update-3-UXUIimprovementsbugs)

  The [existing Library controls](../../../src/BDT.BlueprintLibraryMoves.cs) already resolve the parent of nested matches. Vanilla `BlueprintsLibraryTab.NavigateToItem` handles navigation and reselection by identity. Test two same-name blueprints in different folders without moving or reordering either.

## Planned Features

### Blueprint & File Management
- [ ] **Blueprint editor**: Inspect and edit blueprints directly in-game.
- [x] [Library dimensions and move controls](blueprint-library.md) for ordinary building blueprints and folders. Terrain designation blueprints belong to ATD.

### Transport Tools
- [ ] **Quick replace**: Replace a transport piece with another compatible piece by removing the existing piece and building the replacement (for example, replace a belt piece with a balancer).
- [ ] **Remove a specific product from transport entities**: Extend product removal so the player can choose one buffered product instead of clearing the whole entity. Support entity-level regular and quick removal plus product selection/filtering in the unified AoE removal dialog. Build on the whole-entity removal domain, adapters, accounting, persistence, and selection behavior. Tracked as ticket `07-remove-specific-product.md` in the AoE transport-removal ticket set.

### Markdown & Hub Integration
- [ ] **Auto-publish**: Automatically publish blueprints directly from the game to the hub.

---

## Completed Features

- [x] **Transport product removal** (v0.9.0) — Added regular and quick removal across supported transport entities, a unified area tool with filters and product preview, save-persistent one-shot regular orders, and an explicit adapter API for compatible modded entities.
- [x] **Ground Pollution (Solid Waste / Landfill)** (v0.8.8) — Visual terrain overlay displaying active `Landfill` ground pollution caused by solid waste dumping, with terrain tile scanning, cluster label formatting (`[Pollution(Tiles)]`), and toggle setting.
- [x] **Visible Startup Banner** — Emit BDT version and DLL build timestamp during renderer initialization after `also_log_to_console` is enabled, without duplicated `[BDT]` prefix.
- [x] **Transport Height-Routing Modifier** — Add a modifier key (`Alt`) and toolbox toggle to choose whether transports match the target height as soon as possible (ASAP) or lazily.
- [x] **Throughput AoE Select/Deselect All** (v0.8.1) — Add a master select/deselect all checkbox and a divider to the Throughput Area Tool window, vertically aligned, and implement screen-space label tracking for long transports.
- [x] **Batch Placing** (v0.8.0) — Place/paste all blueprints inside a folder simultaneously in a grid layout with automatic wrapping, cropping, and configurable spacing.
- [x] **Pollution Overlay & Heat Map** (v0.8.0) — Visual 3D overlay and entity highlight glow displaying current pollution/exhaust output, with separate sub-toggles for air, water, ship, and vehicle emissions.
- [x] **Rename Mod & Branding** (v0.3.0) — Renamed the mod to "Blueprint Designer's Toolkit" (BDT), updating the settings tab, thumbnail, and metadata.
- [x] **Settings Icon Upgrade** (v0.2.0a) — Integrated with the shared settings window using the AutoHelpers icon handoff so tab icons render properly.
- [x] **Buildable U1 Transports** (v0.3.0) — Added support for building U1 transports.
- [x] **Throughput Limiter on Transports** (v0.5.0) — Added custom max throughput limits on transports via the entity inspector.
- [x] **Throughput Display / Heat-map** (v0.5.0a) — Consolidated throughput inspector panel, overlay, bottleneck highlight, and heat-map.
- [x] **Sources & Sinks Rate Limiters** (v0.5.0a) — Extended throughput limiter and monitoring capabilities to sandbox sources and sinks.
- [x] **Mori's Upgrade Hook** (v0.3.0) — Replaced the custom AoE upgrade/downgrade tool with a native hook on the 'i' tool combined with instant build.
- [x] **Sandbox-Restricted Instant Actions** (v0.5.0a) — Enforced that instant build, upgrade, and downgrade are active only in Sandbox mode.
- [x] **Content Display on Balancers** (v0.7.0) — Added product buffer content display panels to the balancer (`ZipperInspector`) using reflection to read its internal input and circular output buffers.
- [x] **'Recycle Bin'** (v0.7.0) — Automatically copies deleted/updated blueprints/folders to a recycle bin folder with a configurable name/toggle, suppressing confirmation popups outside of it.
- [x] **Undo Place Blueprint** (v0.7.0) — Transient, in-memory undo stack (Ctrl+Z) to revert blueprint placements, copy-pasting, and force-placements.
- [x] **Layout Box Visualization Mode** (v0.6.2a) — Renders building clearance and occupancy bounding boxes in 3D.

---

## Abandoned / Deferred

- [x] **Allow building transports parallel to terrain ramps** — *Abandoned*. Required highly complex modifications to pathfinder and construction helper constraints. Deferred in favor of the more robust `LegacyBeltConfigurations` settings. See architectural notes in [ramp-slope-mode.md](../abandoned/ramp-slope-mode.md).
