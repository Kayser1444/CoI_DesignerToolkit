# Roadmap

Planned and candidate improvements for Blueprint Designer's Toolkit.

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
