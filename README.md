# Designer Toolkit

Kayser's Blueprint Designer's Toolkit (BDT) is a quality-of-life mod for Captain of Industry blueprint creators.

It is built around one rule: **designer-only, consumer-free**. Players who download and use your blueprints do **not** need this mod installed. BDT helps with creating, documenting, updating, inspecting, testing, and cleaning up blueprints, but the output remains normal vanilla-compatible blueprint data.

Download the latest release from the Captain of Industry Hub: https://coigame.com/Mod/1081

## Features

- [Snap-to-present and Nudge mode](#snap-to-present-and-nudge-mode)
- [Library dimensions and organization](#library-dimensions-and-organization)
- [Update blueprint](#update-blueprint)
- [Remembered blueprint folder](#remembered-blueprint-folder)
- [Blueprint recycle bin](#blueprint-recycle-bin)
- [Undo place blueprint](#undo-place-blueprint)
- [Research simulation](#research-simulation)
- [Blueprint operational stats](#blueprint-operational-stats)
- [Copy as Markdown](#copy-as-markdown)
- [Symmetric entity normalization](#symmetric-entity-normalization)
- [Instant build mode](#instant-build-mode)
- [Cut buildings](#cut-buildings)
- [Quick replace](#quick-replace)
- [Infinite zoom](#infinite-zoom)
- [Ruler](#ruler)
- [Match transport tier](#match-transport-tier)
- [Pipe and loose belt direction markings](#pipe-and-loose-belt-direction-markings)
- [Pre-color pipes](#pre-color-pipes)
- [Reservoir insights](#reservoir-insights)
- [Transport cleanup tool](#transport-cleanup-tool)
- [Transport pillar tools](#transport-pillar-tools)
- [Transport product removal](#transport-product-removal)
- [Height filter](#height-filter)
- [Layout box mode](#layout-box-mode)
- [Throughput tools](#throughput-tools)
- [Legacy belt configurations](#legacy-belt-configurations)
- [Material deliveries and pickups](#material-deliveries-and-pickups)
- [Mod settings](#mod-settings)
- [Blueprint decoder tool](#blueprint-decoder-tool)
- [Player docs](#player-docs)

### Snap-to-present and Nudge mode

Press **J** while holding a blueprint or clipboard entry to line it up with existing buildings, construction ghosts or transport connections. The magnet fills as more items match. Each save remembers whether snapping is on.

Press **K** and click once to hold the preview. Use the arrow keys to move one tile at a time. Hold **Shift** for 4 tiles or **Ctrl** for 16. You can change both distances in Player preferences. Pan around or click a colored count to inspect matches and conflicts. Click again to place. Nudge mode also works for ordinary single-stage building placement. See the [placement guide](docs/player/blueprint-placement.md) for elevation, overrides, controls and defaults.

### Library dimensions and organization

Select a blueprint to see its saved dimensions. Move a blueprint or folder to another folder or use the arrows to change its order. See the [Library guide](docs/player/blueprint-library.md).

### Update blueprint

![Update blueprint button](docs/assets/update-blueprint.png)

Select a blueprint in your blueprint book and click **Update** to replace its contents with a fresh area selection.

BDT keeps the blueprint's existing:

- name
- description
- overlap settings
- position in the current folder

This is meant for the usual blueprint-authoring loop: find a small mistake, fix it in-world, update the existing blueprint, and keep the book organized.

### Remembered blueprint folder

![Remembered blueprint folder](docs/assets/remembered-blueprint-folder.png)

BDT remembers the last blueprint book folder you opened and restores it the next time the blueprint window is created.

The last folder follows your player profile across worlds. If a folder is renamed or removed, BDT gracefully falls back to the deepest folder it can still find.

### Blueprint recycle bin

BDT can protect blueprint book edits with a configurable **Recycle Bin** folder.

When enabled, deleting or updating a blueprint/folder first copies it into a root-level recycle bin folder before the original action continues. The copy preserves the original parent folder path under the recycle bin and adds a numeric suffix when needed to avoid name collisions.

Deletions outside the recycle bin skip the normal confirmation popup so cleanup is quick. Deletions inside the recycle bin remain permanent and still use the game's normal confirmation flow.

### Undo place blueprint

BDT adds an in-memory undo stack for blueprint placement and copy/paste actions. The default hotkey is `Ctrl+Z`.

Undo can revert recent placement actions by canceling placed ghosts, deconstructing fully built structures, restoring overwritten pre-existing ghosts or entities, and reverting pasted surface designations or decals.

The undo history is transient runtime state only. It is not serialized into saves, which keeps the mod removable from existing saves.

### Research simulation

In **Sandbox**, select a completed technology in the research tree and click **Suppress** in its details panel. Hover over the button to see how this affects blueprint placement. A red badge marks your choice. Amber badges mark technologies that lose a prerequisite.

Click **Restore** on the same technology to make it available again, or **Restore all** to clear every restriction. You can also right-click a completed technology to toggle suppression.

Open the blueprint library to see which items will be downgraded or skipped. Place a blueprint or a folder to test the result. For example, disable a higher belt tier to see whether the layout works with slower belts.

When a machine downgrades, BDT uses the game's recipe matcher to keep equivalent recipes in their saved order. For example, suppressing Microchip production II keeps the corresponding production stages on the first-tier machines. The placement copy omits recipes with no available match and unavailable product assignments.

Suppressing a crop leaves its slot empty and keeps the rest of the rotation in place. Without Crop rotation, new farms start with the game's default crop. Storage truck permissions, office computing boosts and train fuel slots also follow the simulated research.

Replaying a blueprint from placement history uses the current restrictions. After **Restore all**, you can paste the original tiers and settings again. Switching tiers on a single-building blueprint respects suppression too. Placing without settings uses the defaults available under the simulated research. Ordinary copies and cuts of buildings on the map are unaffected.

The simulation leaves your research progress, global bonuses and library blueprints unchanged. Reloading the world clears the simulation. Anything you already placed stays at the tested tiers and settings.

### Blueprint operational stats

![Blueprint operational stats](docs/assets/blueprint-operational-stats.png)

The blueprint detail panel now separates **Construction cost** from **Operational cost**.

When a selected blueprint contains relevant entities, BDT adds a compact operational summary row showing:

- workers
- electricity
- computing
- maintenance by product

Only non-zero stats are shown, so small blueprints stay clean and large builds get the extra planning information where it belongs. Operational costs assume 100% utilization for included entities.

### Copy as Markdown

![Copy as Markdown button](docs/assets/copy-as-markdown.png)

BDT adds a **Copy as Markdown** button to both the blueprint detail panel and the blueprint folder detail panel.

**Single blueprint** - clicking the button copies a Markdown-formatted summary to the clipboard:

- Blueprint heading and description
- **Components** table - all major entity types and their counts, sorted A-Z
- **Construction** table - all required products and quantities, sorted A-Z
- **Operational** table - entities, workers, electricity, computing, and maintenance products per month

**Blueprint folder** - clicking the button copies a wide Markdown table listing every blueprint in the folder, including blueprints in sub-folders. Each blueprint is a row. Columns include Blueprint name, Folder (relative path within the exported root), Entities, and any workers / electricity / computing / maintenance / construction product columns present across the folder, sorted A-Z. Rows are sorted by folder path, then by blueprint name within each folder.

Markdown export settings let you choose English, local, bilingual, or hybrid names, and separately choose automatic, English, or local number separators.

Example output:

```markdown
## Kayser's Compact Concrete

Kayser's Compact Concrete
The Compactest Concrete

https://hub.coigame.com/Blueprint/Detail/590

| Blueprint | Folder | Entities | Workers | Electricity | Maintenance I / mo | Concrete slab | Construction Parts | Construction Parts II |
|---|---|---|---|---|---|---|---|---|
| Big Concrete (example) | . | 258 | 282 | 13.0 MW | 312 | 200 | 96 | 882 |
| Concrete Slab Stages (chart) | . | 579 | 504 | 17.4 MW | 549 | 280 | 1,3k | 2,1k |
| 1: Double T1 Mixer (24x) | Concrete Slabs | 33 | 16 | 550 kW | 20 | - | 198 | 136 |
```

The output is ready to paste directly into a Hub post or wiki page.

### Symmetric entity normalization

Mitigation/Fix for: https://discord.com/channels/803508556325584926/1405800905646805093/1405800905646805093

![Symmetric normalization result](docs/assets/symmetric-normalization-result.png)

**Normalize symmetric entities** is on by default. Turn it off before capturing a blueprint if rotation or reflection matters to your design, for example when a balancer must feed a particular port first. Changing this setting leaves existing blueprints, direct placement and Quick replace unchanged.

Captain of Industry can treat a functionally identical balancer at rotation 0 and rotation 2 as different, which can block paste-over updates. BDT fixes that at blueprint capture time by resetting symmetric entity rotation and reflection to a canonical orientation.

The normalization pass focuses on the known paste-over problem cases:

- resets supported symmetric entities to a consistent stored orientation
- keeps their blueprint position unchanged
- preserves balancer priority settings where BDT can safely remap them
- skips entities that do not match the supported symmetric layouts

The result is still normal blueprint data. This does not patch blueprint placement and does not require blueprint users to install BDT.

### Instant build mode

BDT includes an Instant Build mode that automatically completes construction, deconstruction, upgrades, and downgrades without consuming materials, workers, or unity. It is intended for sandbox design and testing workflows.

When enabled, BDT turns off the game's built-in insta-build toggle and uses its own completion pass after player commands are processed.

See [Instant Build Mode](docs/player/instant-build-mode.md) for player-facing details.

### Cut buildings

Enable **Cut buildings** under **Build Behaviors** to cut completed buildings and player-laid pavement. Press `X` over a building or `Ctrl+X` to select an area. Paste the selection to place it elsewhere, or press `Esc` to drop it. The tool uses normal demolition and construction and is available after Cut research, or immediately in Sandbox.

See [Cut buildings](docs/player/move-buildings.md) for selection, unique buildings, and undo behavior.

### Quick replace

Place a connector, balancer, sorter or lift over a belt or another supported building. You can replace a single belt end, a disconnected building or a construction ghost. Each group must preserve every existing external connection. Connections inside a group may change.

Green plugs show available connections. Blue plugs show connections that require replacement first. Red plugs mark incompatible ports. A red building preview blocks that group and marks any outside connections it would strand. Hold `Shift` to skip invalid groups. One `Ctrl+Z` undoes the successful parts of a paste together.

Direct placement respects the requested orientation. A blueprint can update an equivalent building in place, keeping priorities on the correct physical ports. **Instant build mode** also applies cosmetic rotations and reflections across the blueprint. Identical orientations never require demolition. With settings copying suppressed, same-type replacements retain their settings by physical port and new or different buildings use game defaults.

BDT orders normal demolition and queues construction until the footprint clears. The queue survives saving and reloading with BDT enabled. **Instant build mode** completes both steps immediately in Sandbox. If a new obstacle appears, BDT cancels the affected group and stops its remaining demolitions. Use undo to restore anything already removed. **Quick replace** is on by default under **Build Behaviors**.

### Infinite zoom

Use the scroll wheel to zoom past the normal camera limits in either direction. With the game's zoom to cursor enabled, zoom in on terrain or a building under the cursor until you are about one meter away. **Infinite zoom** is on by default and can be turned off in BDT settings.

### Ruler

Choose **Ruler** on the toolbar or press **Alt+L**. Drag between any two tiles. The white squares mark the endpoints, the yellow line measures between their centres and the blue lines show the X and Y offsets. Diamonds mark the exact midpoints, including positions between tiles.

The readout shows horizontal distance in tiles, ignoring elevation. A drag of 3 tiles along X and 4 along Y measures 5 tiles. The footprint is 4 × 5 tiles because it counts both ends.

Drag either white square to resize. Drag the yellow line to move the guide. **Shift**-drag an endpoint to move a short guide.

In **Player → Build behaviors → Ruler numbers**, choose **Off** (default), **Center-to-center**, or **Include both end tiles**. A ruler spanning 3 tiles along X and 4 along Y shows 3, 4 and 5 between centers. Including both end tiles gives a 4 × 5 footprint with a diagonal of 6.4 tiles. A straight ruler shows one number.

Drag on empty terrain to add another ruler. Hover over a ruler to highlight it in green and see its measurements. At a crossing, endpoints take priority, then the nearest line. The newest ruler wins ties.

Press **Esc** or switch tools to keep all rulers visible while building. With **Ruler** active, right-click a ruler to remove it or **Shift + right-click** to clear all rulers. During a drag, right-click cancels just that drag.

Rulers stay visible until you remove them or leave the world. You can rebind the shortcut under **Settings → Controls**.

### Match transport tier

When drawing a belt or pipe, snapping to an existing transport borrows its tier for the new route. When both ends connect to different tiers, the new route uses the higher tier. If one end is completed and the other is a ghost, the completed tier takes precedence. Matching also updates eligible ghosts at the connected ends. The next route starts with your original tool selection.

**Match transport tier** is on by default. Turn it off in BDT settings to place an extension at a tier you choose.

### Pipe and loose belt direction markings

Read flow from above, below or either side of a pipe. The top and bottom have a group of chevrons every 1½ tiles. Both sides show the same groups halfway between them, in place of the decorative stripes. Count the chevrons in one group to identify the tier, from one on Pipe I to four on Pipe IV.

To see which way a full loose belt runs while paused, choose **All**. Look for black chevrons on tier I, long blue chevrons on tier II and orange-and-black chevrons inside rectangular panels on tier III.

Set **Extra direction markers** in **Player preferences → Build behaviors**. Changes apply immediately across your worlds.

- **None** keeps the original markings.
- **Ghosts** (default) adds chevrons to previews, plans and construction for pipes and loose belts.
- **All** also adds chevrons to finished pipes and loose belts.

### Pre-color pipes

BDT can give empty fluid and molten pipes an initial color based on connected upstream sources. Multiple source fluids are blended equally, while vanilla flow coloring remains authoritative once products enter the pipe.

Enable **Pre-color pipes** under **Settings → Mods → Blueprint Designer's Toolkit → Player preferences → Build behaviors**. See [Pre-color pipes](docs/player/pipe-pre-coloring.md) for details.

### Energy sources

Open **Statistics → Electricity → Production → Energy sources** for island-wide generation. Choose **Sources** on a producer row to focus on one generator type. For shaft-driven generators, select **Turbine type** to follow a turbine's output back to its steam sources. Click a segment or legend entry to explore it. Click a name above the chart to return to that level.

Percentages refer to the current selection. Hover for the island share. **Current** shows the last simulation tick. The 7-day and 30-day views average all elapsed ticks, including idle time. After loading, the saved averages fill the missing part of each period until live samples replace them.

**Unknown** includes energy in steam buffers and flywheels at load. It can rise when a reserve starts discharging. **Other** covers identified producers without a specific category. Generation is gross, so recovered electricity appears here even if the process also consumes power.

### Reservoir insights

BDT adds a stats icon to Groundwater pump and other virtual resource well inspectors, such as oil wells and modded reservoirs. Open it to see a **Reservoir Insights** tooltip with:

- a rolling monthly reserve-level chart styled with the mined product's characteristic color
- a 10-year annual reserve-level chart
- last year's average monthly draw and, for groundwater, the maximum sustainable monthly draw
- the expected yearly reserve change and estimated years remaining

The sustainable draw estimate uses the Weather difficulty setting. Non-replenishing reservoirs omit that KPI row and calculate depletion directly from actual draw. Historical levels and monthly draws are retained across save and load sessions while BDT is installed.

See [Groundwater Reservoir Insights](docs/player/groundwater-reservoir-insights.md) for details.

### Transport cleanup tool

Press `Alt+Del` to arm transport cleanup, then drag over belts, pipes, lifts, balancers, connectors, or sorters. Eligible entities highlight red and appear in the demolition preview. Release the mouse over the world to remove them.

This is useful before capturing a blueprint because it can strip accidental dangling belts and pipes without touching connected transport lines.

See [Transport Cleanup Tool](docs/player/transport-cleanup-tool.md) for selection rules.

### Transport pillar tools

Use **Remove redundant pillars** (`Alt+Shift+P`) to clear an area without leaving transports unsupported. The tool checks pillars beneath the most usable clearance first. In Sandbox, **Force remove pillar** (`Ctrl+Alt+P`) removes a single clicked pillar regardless of support.

New and updated blueprints automatically omit redundant pillar hints. See [Transport Pillar Tools](docs/player/transport-pillar-tools.md) for details.

### Transport product removal

BDT extends vanilla product removal to lifts, connectors, sorters, and balancers. Their inspectors provide regular removal and quick removal together: regular removal discards eligible products or waits for trucks to collect them, while quick removal clears products immediately for the displayed Unity cost.

The **Remove products in area** tool (default hotkey `Alt+Backspace`) applies the same actions across a drag-selected area. Its dialog can include or exclude each selected entity type, previews the products and quantities that will be affected, and offers **Remove**, **Quick remove**, and **Cancel** actions. Active regular-removal orders survive save and reload while BDT remains installed.

See [Transport product removal](docs/player/transport-product-removal.md) for operation and persistence details.

### Height filter

Filter the visibility of transports, transport pillars, and layout entities (such as sorters, zippers, mini-zippers, and lifts) in the world. This is highly useful for inspecting and managing multi-level logistics or underground layouts.

- `PageUp`: increases the maximum visible level (up to level 6, which shows all heights).
- `PageDown`: decreases the maximum visible level (down to level 0, which shows underground entities only).
- `Shift+PageUp`: steps the transport visibility policy towards **High**.
- `Shift+PageDown`: steps the transport visibility policy towards **Low**.

The **Transport visibility** policy controls how transports spanning multiple levels are filtered:

- **Low**: all inflection points must be at or below the threshold.
- **Medium** (default): a majority of inflection points must be at or below the threshold.
- **High**: at least one inflection point must be at or below the threshold.

Change shortcuts under **Settings | Controls**. Each world remembers its height limit. Choose how transports and pillars respond to the filter under **Player preferences**. Hidden entities are protected from selection to prevent accidental demolition or interaction.

The **Pillar visibility** mode controls how support pillars respond to height filtering:

- **Detached** (default): each pillar evaluates its own vertical segments independently.
- **Attached**: a pillar remains visible whenever a visible transport or elevated structure is attached to it.
- **Top**: a pillar follows the visibility of its top segment.
- **Off**: pillars are hidden whenever any height layer is filtered out.

See [Height Filter](docs/player/height-filter.md) for level behavior and pillar visibility details.

### Layout box mode

Layout Box Mode provides a 3D visualization overlay for static building footprints and vertical clearance. The default toggle hotkey is `Alt+B`.

The overlay renders semi-transparent side walls and more visible roof caps so designers can quickly see where elevated pipes, belts, or other transports can clear existing buildings.

See [Layout Box Mode](docs/player/layout-box-mode.md) for visual details and exclusions.

### Throughput tools

BDT adds a unified **Throughput** inspector panel for transport-style entities, sources, sinks, ports, lifts, balancers, sorters, and connectors.

The monitor can render live averaged flow rates in-world as absolute items/min or as a percent of maximum capacity. Optional glow coloring can turn selected entities into a throughput heat map, using either capacity-based colors or relative-utilization colors. A colorblind-friendly palette and bottleneck glow are available in settings.

The **Throughput Area Tool** lets you drag-select a region and configure throughput display settings in bulk. The default hotkey is `Shift+Alt+T`.

Throughput limiting remains sandbox-only and lets designers test how a blueprint behaves under custom transport, source, or sink capacity limits. Limits are saved per entity in the current save but are not preserved in exported blueprints.

### Legacy belt configurations

BDT includes a **Legacy Belt Configurations** setting for designers who want Update 1 style transport construction. When enabled, transports can turn and change height on the same tile, making compact curvy inclines possible without relying on old copied blueprint fragments.

### Material deliveries and pickups

Select a building, upgrade, belt, pipe or railway track to see a narrow strip directly under the progress bar. It uses the same colors as storage. The green segment starts at the share of materials already delivered and covers the share assigned to trucks, including trucks still heading to collect cargo. The strip stays empty while no trucks are assigned and disappears when all materials arrive.

During dismantling, the pickup segment ends at the share of materials still on site. Hover anywhere on the strip for quantities by product and a count of distinct trucks across the selection. **Pending** shows how many units still need a delivery reservation. Turn off **Show material deliveries and pickups** under **Player preferences** to hide both indicators.

### Mod settings

In a loaded game, open **Esc → Settings → Mods** for player preferences and new world defaults. Press `Alt+M` for current world settings. Change keyboard shortcuts under **Settings → Controls**.

When **Free look mode** uses Alt, Shift, or Ctrl alone, the same modifier can still be used in keyboard shortcuts. Free look retains control during mouse gestures.

- **Player preferences** follow you across worlds. These include building tools, Markdown formatting, overlay colors and the blueprint recycle bin.
- **World settings** remember active overlays, pollution filters, averaging periods, the height limit, legacy belt configurations and Sandbox instant build. **Save as new world defaults** copies these choices for future games.
- **New world defaults** lets you edit those defaults, the initial pause and the first save name independently. A non-default choice in vanilla's setup screen takes precedence. Selecting the shipped value is indistinguishable from leaving it untouched.

Hover the reset arrow on a changed row to see its target. World settings reset to your preferred defaults. The other tabs reset to factory values. Bulk resets require confirmation and leave shortcuts, entity settings and active orders alone.

**Sync via Steam Cloud** is on by default under **Player preferences**. When Steam Cloud is enabled for Captain of Industry, BDT syncs player preferences and new world defaults across PCs on the same Steam account. The current world's tool settings stay in its save.

Each setting uses the most recent change, including resets. If you play offline, your changes stay on this PC until you load a world online. Let Steam finish syncing before switching PCs. You can turn sync off separately for each mod on each PC. Turning it back on takes effect the next time you load a world.

BDT and AFD share one Cloud file. If you reach the file limit, Steam may leave an older save on your PC only.

BDT stores personal choices and new-world overrides in PlayerPrefs. It reads legacy `ModConfigs/DesignerToolkit/BDTsettings.json` values once, then falls back to the first existing save for missing personal preferences. On a later game launch, BDT removes the old file only after verifying that the imported values persisted and the file is unchanged. The shipped `config.json` remains untouched.

### Blueprint decoder tool

The repository includes a browser-based blueprint decoder in [`tools/blueprint-decoder.html`](tools/blueprint-decoder.html). It can parse pasted Captain of Industry blueprint strings and display decoded metadata and entity data for development/debugging workflows.

### Player docs

Additional player-facing notes live in [`docs/player`](docs/player):

- [Area Upgrade Tool](docs/player/area-upgrade-tool.md)
- [Height Filter](docs/player/height-filter.md)
- [Instant Build Mode](docs/player/instant-build-mode.md)
- [Groundwater Reservoir Insights](docs/player/groundwater-reservoir-insights.md)
- [Layout Box Mode](docs/player/layout-box-mode.md)
- [Transport Cleanup Tool](docs/player/transport-cleanup-tool.md)
- [Throughput Tools](docs/player/throughput-tools.md)
- [Environmental Overlays](docs/player/environment-overlays.md)
- [Undo Place Blueprint](docs/player/undo-place-blueprint.md)
- [Blueprint Recycle Bin](docs/player/blueprint-recycle-bin.md)

### Environmental overlays

BDT includes pollution and radiation overlays for inspecting environmental sources while testing a design. Pollution labels and heat maps show averaged emissions from buildings, terrain dumping, transports, vehicles, locomotives, and ships. The radiation overlay shows unsafe radioactive inventory at the local source, including supported buildings, storage buffers, flat conveyors, trucks, connectors, and lifts.

Radiation is sampled at the same daily boundary used by vanilla radiation accounting. It supports configurable averaging, translationless `#N.D#` labels, and optional green highlighting on the source entity. See [Environmental overlays](docs/player/environment-overlays.md) for the settings and source-coverage details.

## Notes

- Compatible with vanilla saves.
- Can be added to or removed from existing saves.
- Requires Captain of Industry Update 4.3 (`0.8.8`) or newer.
- Verified with Captain of Industry through `0.8.9`.
- Blueprint consumers do not need this mod installed.
- UI translations are included for English, German, Spanish, French, Italian, Brazilian Portuguese, Russian, Swedish, and Simplified Chinese.

## Installation

- Download the latest version of the mod from the Captain of Industry Hub.
- Extract the mod folder into your Captain of Industry mods directory (`%AppData%\Captain of Industry\Mods`).
- Enable the mod when loading or starting a new game.

## Build from source

- Install the .NET SDK with .NET Framework 4.8 targeting support.
- Make sure Captain of Industry is installed, or set `CAPTAIN_INDUSTRY_MANAGED_PATH` to the game's `Captain of Industry_Data\Managed` directory.
- For a local build, run `dotnet build DesignerToolkit.sln -c Release`.
- For a release ZIP, follow the [gameplay regression checks](docs/test/gameplay-regression.md) before running `pwsh -File ./build.ps1 -Configuration Release -Package`. The ZIP is created in the project root.

## License

MIT. See [LICENSE](LICENSE).

## Attribution and trademarks

Designer Toolkit is an unofficial, community-made mod for Captain of Industry.

Captain of Industry, MaFi Games, and related names, trademarks, game code, and assets are the property of MaFi Games. This mod is not affiliated with, endorsed by, or sponsored by MaFi Games.

This repository is intended to contain only original mod code and configuration, licensed under the MIT License. It does not intentionally include Captain of Industry game code, game assets, or other MaFi Games intellectual property. If any such material is found to have been included by mistake, I intend to correct it promptly upon discovery or notice.
