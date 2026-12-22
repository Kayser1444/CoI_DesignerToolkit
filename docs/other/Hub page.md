![social media.png](/content-images/a69a7b522d692bec57bf8fc14cef9749d5a87949d008149f9f58f685f041c87f/socialmedia.png)

# 🧰 Kayser's Blueprint Designer's Toolkit

Kayser's Blueprint Designer's Toolkit (BDT) is a quality-of-life mod for Captain of Industry blueprint creators.

It is built around one rule: **designer-only, consumer-free**. Players who download and use your blueprints do **not** need this mod installed. BDT helps with creating, documenting, updating, inspecting, and cleaning up blueprints, but the output remains normal vanilla-compatible blueprint data.

You can update plans and inspect transport throughput in normal play. Sandbox adds tools for testing designs, including instant construction and research simulation.

## ✨ Feature List

- [🧲 Snap-to-present](#snap-to-present)
- [🎯 Nudge mode](#nudge-mode)
- [📏 Ruler](#ruler)
- [📐 Library dimensions and organization](#library-dimensions-and-organization)
- [🔁 Update blueprint](#update-blueprint)
- [📂 Remembered blueprint folder](#remembered-blueprint-folder)
- [↩️ Undo place blueprint](#undo-place-blueprint)
- [♻️ Blueprint recycle bin](#blueprint-recycle-bin)
- [🔬 Research simulation](#research-simulation)
- [📊 Blueprint operational stats](#blueprint-operational-stats)
- [📝 Copy as Markdown](#copy-as-markdown)
- [🧩 Symmetric entity normalization](#symmetric-entity-normalization)
- [⚡ Instant build mode](#instant-build-mode)
- [✂️ Cut buildings](#cut-buildings)
- [🔄 Quick replace](#quick-replace)
- [🚚 Material deliveries and pickups](#material-deliveries-and-pickups)
- [🔍 Infinite zoom](#infinite-zoom)
- [🔗 Match transport tier](#match-transport-tier)
- [➡️ Extra direction markers](#extra-direction-markers)
- [🎨 Pre-color pipes](#pre-color-pipes)
- [🧹 Transport cleanup tool](#transport-cleanup-tool)
- [🗑️ Transport product removal](#transport-product-removal)
- [👁️ Height filter](#height-filter)
- [📦 Layout box mode](#layout-box-mode)
- [📤 Batch placing](#batch-placing)
- [🏭 Pollution overlay](#pollution-overlay)
- [💧 Reservoir insights](#reservoir-insights)
- [☢️ Radiation overlay](#radiation-overlay)
- [🚦 Throughput tools](#throughput-tools)
- [🚧 Legacy Belt Configurations](#legacy-belt-configurations)
- [⚙️ Mod settings](#mod-settings)

### 🧲 Snap-to-present

Upgrading a factory from a staged blueprint? Hold the next stage over the first and press **J**. The preview lines up with nearby buildings, construction ghosts and compatible transport connections. A single port can be enough to line up an extension.

The magnet fills as more buildings and transports match. Hover over it for the count. Even a full magnet can leave an obstruction, so use **Nudge mode** to check the fit.

Snapping also works with copied and cut selections. It keeps your orientation. Use **Q** or **E** to set the height yourself and keep snapping horizontally. When you drag out a row, only the first copy snaps.

### 🎯 Nudge mode

Press **K** and click once to hold the preview without placing anything. Pan around, rotate the camera and use the **arrow keys** to move the preview one tile at a time in the direction you see on screen. You can also rotate, flip or adjust the height. Snapping pauses while the preview is held.

For longer moves, hold **Shift** for 4 tiles per step or **Ctrl** for 16. You can adjust both distances in **Player preferences**.

Click a colored count to center the camera on each affected item.

- **Red** items will be skipped even with Shift.
- **Yellow** items need Shift to confirm a replacement or override.
- **Green** items match or connect to existing structures.

Click again to place. **Shift-click** also keeps Nudge mode ready for another copy. **Right-click** or **Esc** returns to regular placement.

You can nudge a single building from the construction menu too. Use the usual controls for multi-step placement such as choosing a lift’s height. Rebind **J**, **K** and each arrow under **Settings → Controls**.

### 📏 Ruler

Choose **Ruler** on the toolbar or press **Alt+L**. Drag between two tiles at any angle. The yellow line measures the horizontal distance between tile centers. Blue lines show the X and Y offsets. Diamonds mark the midpoints.

For example, drag 3 tiles along X and 4 along Y. The yellow line measures 5 tiles. The footprint is 4 × 5 tiles because it includes both ends.

Drag either white square to resize the guide. Drag the yellow line to move it. For a short guide, you can also **Shift-drag** either square to move it.

Switch tools or press **Esc** to leave the guide visible while you build. Reopen **Ruler** and right-click to clear it, or drag elsewhere to start a new measurement.

### 📐 Library dimensions and organization

Select a blueprint in the Library to see its saved footprint in tiles and vertical span in levels. The measurements include foundations, transports, surfaces and decals.

Use the four-way arrow under the description to choose a destination for a blueprint or folder, then click **Move here**. The left and right arrows move it one position at a time within its group. Folders stay ahead of blueprints.

### 🔁 Update blueprint

![update-blueprint.png](/content-images/b5ef0dc2ec2d4688e5e6ba65c08dcf67d831bc3e8b92312554fb003ec55bad2a/update-blueprint.png)

Select a blueprint in your blueprint book and click **Update** to replace its contents with a fresh area selection.

BDT keeps the blueprint's existing:

- name
- description
- overlap settings
- position in the current folder

This is meant for the usual blueprint-authoring loop: find a small mistake, fix it in-world, update the existing blueprint, and keep the book organized.

### 📂 Remembered blueprint folder

![remembered-blueprint-folder.png](/content-images/bd11e3f67062aa6a456a334fd50decd89667a29c4f4eda166bfff902f968fc91/remembered-blueprint-folder.png)

The blueprint book reopens in the last folder you used, even when you switch worlds. If you rename or remove that folder, BDT opens the closest parent folder it can find.

### ↩️ Undo place blueprint

![image.png](/content-images/6317e39203bb1c4943a13793c1b1692303f59c9871e8c8b0126cf60f16fc5dff/image.png)

BDT adds an in-memory undo stack for blueprint placement, copy-paste, and force-placement actions. The default hotkey is `Ctrl+Z`. Undo can cancel placed ghosts, deconstruct or sandbox-destroy newly placed structures, restore overwritten pre-existing ghosts or entities, and revert pasted surface designations or decals. Undo history is transient and is not saved into save files.

### ♻️ Blueprint recycle bin

![image.png](/content-images/1c6083abec1bcd0151d2850c5ed3c7cc6acd8077a1a6a38f24a07fa71e9c856c/image.png)

BDT can copy deleted or updated blueprints/folders into a configurable root-level recycle bin folder before the original action completes. The copy preserves the original parent folder path under the recycle bin and adds numeric suffixes to avoid name collisions. Deletions inside the recycle bin remain permanent and use the normal confirmation popup.

### 🔬 Research simulation

To check how a blueprint will work earlier in the game, open the research tree in **Sandbox**. Select a completed technology and click **Suppress**, or right-click the technology. Red badges mark your choices. Amber badges mark technologies that lose a prerequisite.

Open the blueprint library to see what will downgrade or be skipped. For example, suppress **Microchip production II** and place a blueprint that uses second-tier microchip machines. The first-tier machines keep the matching production stages in their saved order. Recipes that are unavailable at that tier are omitted.

You can test a whole folder or paste a blueprint again from history. Click **Restore** to bring back one technology or **Restore all** to clear the simulation. Reloading the world also clears it. Your research and saved blueprints stay unchanged. Buildings you already placed keep their tested tiers and settings.

### 📊 Blueprint operational stats

The blueprint detail panel now also shows **Operational cost**.

![image.png](/content-images/28270ee822ebebec10052cc074ece1569a38ba91f7dc2640066033dcb2783cdd/image.png)

When a selected blueprint contains relevant entities, BDT adds a compact operational summary row showing:

- workers
- electricity
- computing
- maintenance by tier

Only non-zero stats are shown, so small blueprints stay clean and large builds get the extra planning information where it belongs. Operational costs assume 100% utilization on all entities.

### 📝 Copy as Markdown

![image.png](/content-images/786bf604956dbf2eb157e4db3e6e7bc0f4c816bc95439d6a39fa5b6bf437c086/image.png)

BDT adds a **Copy as Markdown** button to both the blueprint detail panel and the blueprint folder detail panel.

The language used for table headers and product/entity names is controlled by the **Markdown table language** setting in Mod Settings (see below). The default is **English**.

**Single blueprint** - clicking the button copies a Markdown-formatted summary to the clipboard:

- Blueprint heading and description
- **Components** table - all major entity types and their counts, sorted A-Z
- **Construction** table - all required products and quantities, sorted A-Z
- **Operational** table - entities, workers, electricity, computing, and maintenance products per month

**Blueprint folder** - clicking the button copies a wide Markdown table listing every blueprint in the folder, including blueprints in sub-folders. Each blueprint is a row. Columns include Blueprint name, Folder (relative path within the exported root), Entities, and any workers / electricity / computing / maintenance / construction product columns present across the folder, sorted A-Z. Rows are sorted by folder path, then by blueprint name within each folder.

Example output (folder):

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

Rendered in markdown as:

## Kayser's Compact Concrete

Kayser's Compact Concrete The Compactest Concrete

https://hub.coigame.com/Blueprint/Detail/590

| Blueprint | Folder | Entities | Workers | Electricity | Maintenance I / mo | Concrete slab | Construction Parts | Construction Parts II |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Big Concrete (example) | . | 258 | 282 | 13.0 MW | 312 | 200 | 96 | 882 |
| Concrete Slab Stages (chart) | . | 579 | 504 | 17.4 MW | 549 | 280 | 1,3k | 2,1k |
| 1: Double T1 Mixer (24x) | Concrete Slabs | 33 | 16 | 550 kW | 20 | \- | 198 | 136 |

The output is ready to paste directly into a Hub post or wiki page.

### 🧩 Symmetric entity normalization

![symmetric-normalization-result.png](/content-images/b668e393f133cabe73642be461496f2eb16923445f79b6bafbd990aac5d67fbd/symmetric-normalization-result.png)

Mitigation/Fix for: https://discord.com/channels/803508556325584926/1405800905646805093/1405800905646805093

**Normalize symmetric entities** is on by default. Turn it off before capturing a blueprint to keep exact rotations and flips. This matters when a design depends on which output receives the first item.

Captain of Industry can treat a functionally identical connector at e.g. rotation 0° and rotation 90° as different, which can block paste-over updates. BDT fixes that at blueprint capture time by resetting symmetric entities' rotation and flip-state to a canonical orientation.

The normalization pass focuses on the known paste-over problem cases:

- resets supported symmetric entities to a consistent stored orientation
- keeps their blueprint position unchanged
- preserves balancer priority settings
- skips entities that do not match the supported symmetric layouts

The setting only affects blueprint capture. The resulting blueprints work without BDT.

This is a passive feature that allows you to freely place connectors, balancers, and lifts in multi-tier blueprints without worrying about their orientation.

### ⚡ Instant build mode

BDT includes an Instant Build mode (configurable in Mod Settings) that automatically and instantly completes construction, deconstruction, upgrades, and downgrades without consuming materials, workers, or unity. The benefit over the vanilla insta-build toggle is that you don't need to unpause the game and risk having products end up in the wrong places when your build is being modified.

Enabling this feature turns off the game's built-in insta-build toggle. Surface placement and clearing also complete automatically in Sandbox, including while the game is paused.

Buildings placed while Planning Mode is enabled remain paused until you unpause their construction.

Migrated from Moriarty's Utilities++, with permission. (Thanks @Mori!)

### ✂️ Cut buildings

Enable **Cut buildings** under **Build Behaviors** in Mod Settings. Press `X` over a completed building or `Ctrl+X` to select an area. The Buildings, Surfaces, and Decals filters control what goes into the cut. Surfaces includes finished player-laid pavement and pending paving designations. The tool is available after Cut research, or immediately in Sandbox.

Cut starts demolition for ordinary buildings. Unique buildings stay in place until you confirm a destination, and their replacements wait until the originals are gone. Canceling demolition for a batch’s only unique building leaves it in place and lets the rest of the move continue. If the batch started with several unique buildings, canceling one of their demolitions stops the move and the batch’s remaining demolition.

You can cut part of a belt or pipe. Check the highlight to see which section will be removed. Hold `Shift` to place multiple copies or drag out a row. Press `Ctrl+V` to recall the selection. Only the first placement moves the originals.

Press `Esc` to drop the selection. Demolition already ordered continues. Press `Ctrl+Z` to undo a cut or move. Blocked moves retry automatically.

### 🔄 Quick replace

![image.png](/content-images/b7f11a25bca30de9cb328120b92b161dfc9227eb27e8de048ca5af0e4d8f1a14/image.png)*Quick replace allows queueing a demolish before a build.*

Place a connector, balancer, sorter or lift over an existing belt, building of one of these types, or construction ghost. A single belt end works too. Each replacement group must keep all connections to the outside. Internal connections may change.

Green plugs connect immediately. Blue plugs connect after replacement. Red plugs show incompatible ports. A red building preview marks an invalid group and highlights any outside ports that would lose their connection. Hold `Shift` to skip invalid groups. One `Ctrl+Z` undoes the successful parts of a paste together.

BDT queues construction after normal demolition. The queue survives reloading with BDT enabled. A new obstacle cancels the affected group and stops its pending demolitions. Undo can restore parts already removed.

Direct placement respects rotation and reflection. A blueprint can reconfigure an equivalent building in place. In Sandbox, **Instant build** also applies cosmetic rotations and flips. Copied settings take precedence. When you exclude settings, same-type replacements keep priorities on the same physical ports and other buildings use the game defaults.

### 🚚 Material deliveries and pickups

![image.png](/content-images/9d3b87f61988161e053a2f4a80ccbdc50a24e7dc070bb27ba39a8d25460fba0f/image.png)*A construction part delivery bar is shown below the construction status.*![image.png](/content-images/92a8c85a15c41930e5629e92cf6e679b7703e1a16944ceeee2a77baeca49d208/image.png)*Hovering over the construction delivery bar displays a tooltip with detailed status.*

Select a building, upgrade, belt, pipe or railway track. The thin strip under the progress bar works like the one on storage. Green starts where delivered materials end and shows the share assigned to trucks. During demolition, the strip shows assigned pickups.

Hover anywhere on the strip to see quantities by material and a live count of assigned trucks. **Pending** shows how many units still need a delivery reservation. A truck serving several sections counts once.

Both indicators are on by default. To hide them, turn off **Show material deliveries and pickups** under **Player preferences**.

### 🔍 Infinite zoom

The scroll wheel zooms past the game's normal limits in both directions. **Infinite zoom** starts enabled and can be turned off in BDT settings.

### 🔗 Match transport tier

When you connect a new belt or pipe to an existing transport, the route borrows that transport's tier. If the two ends differ, the new route uses the higher tier. When a completed transport meets a ghost, the completed tier takes priority and matching adjusts eligible ghosts at the connection. Completed transports keep their current tiers.

When starting a belt from a lift, BDT checks the belt on the opposite side. The tool returns to your selected tier after placement or cancellation. **Match transport tier** starts enabled. Turn it off in BDT settings to choose the tier of an extension yourself.

### ➡️ Extra direction markers

Follow pipe flow through tight bends and from the side. The top and bottom have twice as many groups of chevrons. Both sides show groups halfway between them, replacing the decorative stripes. Each group still shows the pipe tier, from one chevron on Pipe I to four on Pipe IV.

Choose **Extra direction markers** under **Player preferences → Build behaviors**.

- **Ghosts** (default) adds markers to placement previews, planned pipes and pipes under construction.
- **All** also adds markers to finished pipes.
- **None** keeps the original markings.

### 🎨 Pre-color pipes

![image.png](/content-images/50b311d8b332645fc508490dfa4dc0e9c12ab18822a7cb04e79d79635a7d9904/image.png)*Screenshot of pre-colored pipes.*

BDT can give empty fluid and molten pipes an initial color based on their connected upstream sources. Multiple source fluids are blended equally. Once a pipe contains products, vanilla transport coloring takes over and fades toward the color determined by its current contents and flow.

Enable **Pre-color pipes** under **BUILD BEHAVIORS** in Mod Settings. The affected connected cluster refreshes when topology, recipes, source products, or construction changes, including while the game is paused.

### 🧹 Transport cleanup tool

Press `Alt+Del` and drag an area to preview which entities will be demolished. The preview shows the selected entities and their counts by type. Cleanup picks up disconnected belts and pipes, along with lifts, balancers, connectors, and sorters with fewer than two connected ports. To keep input and output transports out of the selection, terminate them with a source or sink.

Change the shortcut under **Settings | Controls**.

Migrated from Moriarty's Utilities++, with permission. (Thanks @Mori!)

### 🗑️ Transport product removal

![image.png](/content-images/073be4c4448bd9218f4b6b8db57eee0f9e034331fca2fad25578a5a5c7d79a54/image.png)

BDT adds regular product removal to lifts, connectors, sorters, and balancers, placing it beside the familiar quick-removal action in their inspectors. Regular removal mirrors vanilla transports: eligible products are discarded immediately and truck-loadable products wait for normal vehicle collection. The entity does not accept or output products until that one-shot removal order is empty or cancelled.

The **Remove products in area** tool (default hotkey `Alt+Backspace`) lets you drag across a complete design and handle those products in bulk. The dialog highlights the selected entities, lets you toggle individual entity types, previews all affected products graphically, and provides three live actions:

- **Remove** sends or refreshes regular removal orders
- **Quick remove** clears the selected products immediately for the displayed Unity cost
- **Cancel** cancels active regular removal orders in the selection

Regular removal orders persist through saving and reloading while BDT remains installed. Product sources and sinks are intentionally excluded.

On Update 4.3, removal previews and actions also include the mini-zipper reserve introduced in game build 624. Selective removal keeps retained products available for normal transport after the order finishes.

### 👁️ Height filter

BDT features a Height Filter rendering system that allows players to filter the visibility of transports, transport pillars, and layout entities (such as sorters, zippers, mini-zippers, and lifts) in the world.

Adjusting the visible height levels makes it significantly easier to inspect and manage multi-tier pipe stacks, layered belt paths, or dense underground logistics without visual clutter. The **Transport visibility** policy controls how transports that span multiple levels are hidden or shown.

- `PageUp`: increases the maximum visible level (up to level 6, which shows all heights).
- `PageDown`: decreases the maximum visible level (down to level 0, which shows underground entities only).
- `Shift+PageUp`: steps the transport visibility policy towards **High**.
- `Shift+PageDown`: steps the transport visibility policy towards **Low**.

The **Transport visibility** policy has three modes:

- **Low**: all inflection points of the transport must be at or below the threshold layer.
- **Medium** (default): a majority of the inflection points must be at or below the threshold layer.
- **High**: at least one inflection point must be at or below the threshold layer.

Change shortcuts under **Settings | Controls**. Each world remembers its height limit. Choose how transports and pillars respond to the filter under **Player preferences**. Hidden entities are protected from selection to prevent accidental demolition or interaction.

The **Pillar visibility** mode controls how support pillars respond to height filtering:

- **Detached** (default): each pillar evaluates its own vertical segments independently.
- **Attached**: a pillar remains visible whenever a visible transport or elevated structure is attached to it.
- **Top**: a pillar follows the visibility of its top segment.
- **Off**: pillars are hidden whenever any height layer is filtered out.

Freely adopted from Moriarty's Utilities++ mod, with permission. (Thanks @Mori!)

### 📦 Layout box mode

![image.png](/content-images/bbeb6ccd80846d7905432af3b3001f07f75c5fcab5e4804bb542032f9488aaad/image.png)Layout Box Mode renders 3D building footprint and clearance boxes so designers can see where elevated pipes, belts, and other transports can pass over existing structures. Aprons--tiles reserved for vehicle traversal--are displayed in an alternate color (green). The default toggle hotkey is `Alt+B`.

### 📤 Batch placing

![image.png](/content-images/9966d6fee3221ccbe2a4ea3f9fdb51456953db13a29b2ac8dd07b6715e36af78/image.png)

![image.png](/content-images/1f910df1211d43d36d1baf76176a46b90da28169cf9038d8b65dc9e30e121055/image.png)

BDT introduces a **Place all** button inside the blueprint folder detail panel. Clicking this spawns ghosts of all direct child blueprints side-by-side in a single cursor placement.

- Blueprints are organized in a grid layout.
- If the total width of a row exceeds **512 tiles**, BDT automatically wraps placements to a new row.
- If the total height exceeds **512 tiles**, BDT automatically crops remaining blueprints to stay safely within the game's placement limits.
- Supports configurable spacing (from `0` to `12` tiles) between blueprint instances, adjustable in Mod Settings.

### 🏭 Pollution overlay

![image.png](/content-images/2bd33bff2e2d2c752e2c6174827bac57bbb6c62bacdcddda1a709492b33237aa/image.png)

BDT features a real-time **Pollution Overlay** and **Heat Map** system to monitor and visualize island exhaust rates.

- **Pollution Labels**: Displays daily-averaged emission rates (items/min) as floating world-space labels above factories, waste outfalls, vehicles, locomotives, and ships.
- **Heat Map Glow**: Renders screen-space and 3D configurable-color glow outlines indicating relative emission rates. Low emitters receive tiny, whisper-thin backing glows, while major polluters project wide, prominent halos.
- **Common Comparison Pool**: Emissions are scaled linearly against a shared global pool of all currently active layers, allowing players to compare different pollution types (like wastewater outfalls against diesel exhausts). Hiding specific layers in settings dynamically re-calculates the comparison pool.
- **Dynamic Camera-Zoom Scaling**: Opacity and glow radius scale up dynamically as the camera zooms out, ensuring indicators remain bold and readable from high altitudes.
- **Filters & Configurable Averaging**: Customize average calculations (default 360 days) and toggle Air, Ground/Water, Vehicle, or Ship overlays independently.

### 💧 Reservoir insights

![image.png](/content-images/1a254b680cfb88da1e054e4053f9e7188762edef9f8dff7d21b79384044ccde9/image.png)BDT adds a stats icon to Groundwater pump and other virtual resource well inspectors (such as oil wells and modded reservoirs) that opens a rich **Reservoir Insights** tooltip.

- **Monthly history**: A rolling bar chart shows the current level and the latest 12 monthly reserve snapshots, styled with the mined product's characteristic color (with low-reserve values highlighted).
- **Yearly history**: A second bar chart shows the current level and up to 10 annual snapshots taken on January 1.
- **Sustainability indicators**: For groundwater, see the last year's average monthly draw, the maximum sustainable monthly draw after year 10, and the expected yearly reserve change. Sustainable replenishment is calculated from the Weather difficulty setting; the Rainwater yield setting does not affect groundwater. Non-replenishing reservoirs omit the sustainable draw row and compute depletion directly from draw.
- **Depletion estimate**: When the reservoir is shrinking, BDT estimates the years remaining and highlights reservoirs with fewer than 10 years expected remaining.

The history is retained across save and load sessions while BDT is installed. It is stored as mod cache data and does not add custom entities or save payloads.

### ☢️ Radiation overlay

![image.png](/content-images/4f7c5b659abe247a470559f041c0f3bbe2a10b25a7ecef119d948d1454e590a8/image.png)

BDT also includes a **Radiation Overlay** for locating unsafe radioactive inventory during design testing. It samples at the same daily boundary as vanilla radiation accounting and displays local amounts using translationless `#N.D#` labels.

- **Local source coverage**: Inspects supported machines, storage buffers, connectors, lifts, flat conveyors, and trucks. Reactor and radioactive-waste-storage buffers are excluded as vanilla-safe storage. On game builds that support native prototype shielding, protected production buildings are also excluded from new samples; existing averages decay over the configured history window.
- **Green entity glow**: Optionally highlights the source entity or vehicle itself, with intensity scaled against the strongest currently visible source and a fixed zero baseline.
- **Configurable averaging**: Uses a sliding window of `0` to `360` game days, defaulting to 30 days. Setting it to `0` disables data collection.
- **Hotkey**: Toggle the overlay with `Alt+R`.

### 🚦 Throughput tools

BDT adds a unified **Throughput** inspector panel for transport entities: belts, pipes, channels, sources, sinks, lifts, balancers, sorters, and connectors. It combines live monitoring with the existing sandbox-only limiter controls, so you can see what a design is actually moving and, in sandbox mode, test how it behaves under custom capacity limits, or measure its output precisely.

The throughput monitor can display averaged flow rates in the world as either:

- absolute throughput in items/min
- percent of the entity's maximum capacity

Set the **Default throughput averaging period (days)** in BDT's **Throughput** settings. It starts at 30 game days and applies to entities without an individual averaging period. Adjust periods for individual entities in the inspector or in bulk with the Throughput Area Tool.

![image.png](/content-images/85bf7e25f9d01b7ef2b8abec9e767fad4bd4478202e2b1910d8ab08aa609fb6e/image.png)

The in-world overlay can also turn the selected entities themselves into a glowing **Throughput coloring (heat map)**. Instead of only tinting the numbers, BDT lights up the belts, pipes, ports, and layout entities underneath them, so busy lanes and starving lines are visible at a glance even in a dense blueprint test rig.

- **Capacity** mode colors the entity glow by the entity's maximum transport capacity.
- **Relative** mode colors the entity glow by how heavily the entity is being used.
- A colorblind-friendly blue/yellow/red palette is available in Mod Settings.
- Near-saturated entities get a stronger pulsing bottleneck glow, making cramped parts of a design easier to spot.

![image.png](/content-images/02b14618ac2ad76734545c73a4c53120522fd11e2810bbb3de95aa0870f324ce/image.png)\
\
For larger designs, the new **Throughput Area Tool** lets you drag-select a region and configure throughput display settings in bulk. The default hotkey is `Shift+Alt+T`.

The area window groups selected entities by type, lets you toggle display visibility per group, and can apply a shared averaging period without closing the window. This is useful when you want to light up a full bus, production block, or testing rig without clicking every belt and pipe one by one.

![Skärmbild 2026-06-12 154718.png](/content-images/192dd7f98dbf7cd855f7167ae81c4d5be287f75ec27057c714f64a8f1db0ee98/Sk%C3%A4rmbild2026-06-12154718.png)

Throughput limiting remains available in sandbox mode. Limits are saved per entity but are not preserved in blueprints.

This allows you to test your designs thoroughly before capturing the blueprint.

### 🚧 Legacy Belt Configurations

![image.png](/content-images/a0db078ba7b3b8e3eb9344de8f0b42b07db4e840078c19c9af54decd9c2ec688/image.png)

Turn on **Allow curvy incline belts** under **World settings** to let a transport turn and change height on the same tile, as in Update 1. Each world remembers its own choice.

Before, U1-style belts were only possible to integrate in modern designs through tedious copy-pasting from an older blueprint or save file.

### ⚙️ Mod settings

BDT adds a **Mod Settings** panel, accessible from the top-right **M** button in the mod menu or with the keyboard shortcut `Alt+M`.

![image.png](/content-images/d8738776e313704bf3ee98b162eef95068ce9f34d4ec0e6130cc5c36fc192984/image.png)

**Markdown table language** controls which language is used for table headers and product/entity names when copying Markdown:

| Mode | Behavior |
| --- | --- |
| **English** | English headers and names (default) |
| **Local** | Current game language |
| **Both** | English tables first, followed by local-language tables |
| **Hybrid** | Local text first, with English in parentheses where strings differ |

**Markdown number format** controls decimal and thousands separators in copied Markdown:

| Mode | Behavior |
| --- | --- |
| **Auto** | English tables use English separators; local and hybrid tables use the current game locale |
| **English separators** | Force English separators everywhere |
| **Local separators** | Force current-language separators everywhere |

- **Player preferences** follow you across worlds. Choose your building tools, Markdown format, overlay colors and whether throughput appears as a number or a percentage.
- **World settings** stay with each save. **Snap-to-present** starts off. Pressing **J** updates this setting immediately. Other world settings include active overlays, pollution filters, averaging periods, height limits, legacy belts and Sandbox instant build. Use **Save as new world defaults** to reuse those choices in future games.
- **New world defaults** lets you change those starting values, the initial pause and the first save name. A non-default choice on the game's setup screen takes precedence.

Hover over a changed setting's arrow to see the value it will restore. World settings reset to your preferred defaults. The other tabs reset to their original values. Resetting a whole tab requires confirmation.

**Sync via Steam Cloud** is on by default under **Player preferences**. When Steam Cloud is enabled for Captain of Industry, BDT syncs player preferences and new world defaults across PCs on the same Steam account. The current world's tool settings stay in its save.

Each setting uses the most recent change, including resets. If you play offline, your changes stay on this PC until you load a world online. Let Steam finish syncing before switching PCs. You can turn sync off separately for each mod on each PC. Turning it back on takes effect the next time you load a world.

BDT and AFD share one Cloud file. If you reach the file limit, Steam may leave an older save on your PC only.

BDT automatically imports settings from `ModConfigs/DesignerToolkit/BDTsettings.json` into player preferences. It removes the old file only after a later launch verifies the imported values and confirms that the file is unchanged.

## 📌 Notes

- Compatible with vanilla saves.
- Can be added to or removed from existing saves.
- Requires Captain of Industry Update 4.3 (`0.8.8`) or newer.
- Blueprint consumers do not need this mod installed.
- UI translations included for English, German, Spanish, French, Italian, Brazilian Portuguese, Russian, Swedish, and Simplified Chinese.

## 📦 Installation

- Download the latest version of the mod from the Captain of Industry Hub.
- Extract the mod folder into your Captain of Industry mods directory (`%AppData%\Captain of Industry\Mods`).
- Enable the mod when loading or starting a new game.

## 📜 License

MIT. See [LICENSE](LICENSE).

## ⚖️ Attribution and trademarks

Designer Toolkit is an unofficial, community-made mod for Captain of Industry.

Captain of Industry, MaFi Games, and related names, trademarks, game code, and assets are the property of MaFi Games. This mod is not affiliated with, endorsed by, or sponsored by MaFi Games.

This repository is intended to contain only original mod code and configuration, licensed under the MIT License. It does not intentionally include Captain of Industry game code, game assets, or other MaFi Games intellectual property.