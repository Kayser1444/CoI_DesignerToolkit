# Blueprint Designer's Toolkit Private Changelog

This private changelog tracks in-progress and alpha changes for maintainers and testers. Public release notes still live in `changelog.txt` and are updated only when packaging or releasing.

## v0.20.1 [unreleased]

## v0.20.0 [released]

- Trace gross electricity generation by energy source across the island or for a generator type. Follow turbine output back to fuels, reactors and recovered energy. Include product colors, icons, clickable breadcrumbs and island shares.
- Compare current generation with 7-day and 30-day averages. Save compact averages per source and replace them with live observations after loading. Existing steam and shaft energy starts as Unknown.
- Move player preferences and new world defaults to Settings → Mods. Keep current world settings in Alt+M.

## v0.19.0 [released]

- Extend Extra direction markers to loose belt sides. Choose All to see black T1, long blue T2 and orange-and-black T3 chevrons on full, stationary belts.
- Fix a one-tile jump when starting a drag from a snapped building preview. Use the same cursor rounding as the active drag.

## v0.18.1 [packaged]

- Keep multiple rulers visible while building. Hover to highlight a ruler and read its measurements. At crossings, prefer endpoints, then the closest line, then the newest ruler. Right-click removes one ruler and Shift + right-click clears all. Canceling a drag preserves existing guides.
- Add **Ruler numbers** to Player preferences. Show center-to-center measurements or include both end tiles. Diagonal rulers show both offsets and the diagonal, while straight rulers show one value. Numbers are off by default.
- Cover ruler labels, selection, editing and removal in the automated gameplay suite. Verify the tested candidate before packaging and record the ZIP hash for handoff.
- Keep the 0.8.9 wiki export tooling separate from the playable mod and update the ruler guide.

## v0.18.0 [released]

- Add **Ruler** (Alt+L). Drag between tile centres at any angle to see X and Y offsets, straight-line distance, the inclusive footprint and midpoint marks. Resize either end, drag the yellow line to move the guide or leave it visible while building.
- Add **Extra direction markers** to Player preferences. **Ghosts** (default) doubles the top and bottom markings and replaces side stripes with staggered chevrons on previews, planned pipes and pipes under construction. **All** includes finished pipes. **None** keeps the original markings. Each group retains the pipe tier’s chevron count.
- Hold Shift or Ctrl with a nudge direction to move a fixed preview 4 or 16 tiles. Both distances are adjustable in Player preferences. Holding a direction uses the current modifier on every step. Ctrl takes priority over Shift and preserves the height of a fixed copied lift.

## v0.17.0 [released]

- Add Snap-to-present for Library and clipboard placement, including single copied or cut buildings and fixed-height lifts. Match nearby buildings, ghosts, tier upgrades, transport paths and compatible ports without changing orientation. Keep the chosen anchor stable across snapshot refreshes. The magnet and tooltip count unique matching items.
- Add camera-relative Nudge mode to single-stage placement. Fix the preview before committing, inspect it from another angle, rotate, flip, adjust elevation or move it a tile at a time. Preserve the anchor during inspection. Shift applies on confirmation and supports repeat placement. The first copy in a normal drag can snap.
- Show separate counts for skipped items, changes that need Shift and existing matches or connections. Cycle through each group with the camera and show the game's validation details. Keep ordinary new construction out of the counts.
- Register independent shortcuts for J, K and all four directions. Store Snap-to-present per world and in new world defaults, initially off. Keep Nudge mode local to placement.
- Measure saved Library dimensions including foundations, stacked entities, surfaces, decals and transport paths, independently of research simulation. Add destination selection and reordering for blueprints and folders, including search results. Reuse native Library operations and refresh controls after a research change.
- Run the standalone undo hook test on .NET 8 with a version check against the shipped Harmony assembly. This keeps 0.8.9 method bodies readable without changing the mod's runtime.
- Build with AutoHelpers `3d9aef9` for the shared Library controls. Add Debug placement and Library fixtures, offline geometry and placement contracts, player guides and translations in all nine locales.

## v0.16.1 [released]

- Fix right-click suppression and restoration on completed Sandbox research tiles. A mouse press and release can reach the research tree without a Unity context click. Match the button, pointer and tile, ignore tree drags and leave normal research controls alone.

## v0.16.0 [released]

- Add Sandbox research simulation. Suppress or restore completed technologies from the research tree. Show dependent restrictions, respect alternate prerequisites and shared unlocks, and reset the simulation on world load.
- Apply simulated availability to the library preview, blueprint and folder placement, placement history, tier switching and new building defaults when pasting without settings. Preserve saved blueprints, actual research, world copies and cuts.
- Use the game's recipe matcher for downgraded machines, including tier-specific microchip stages. Preserve crop and fuel slot positions, honor the Crop rotation prerequisite, filter truck groups and disable unavailable office computing boosts.
- Keep construction defaults tied to the original click when commands are split or deferred, including farmland preparation.
- Resolve pavement and decal IDs in the destination world when placing folders. Check availability using the tile APIs shared by 0.8.8 and 0.8.9.
- Add French and translate the research controls in every supported language. Check locale keys and the current AutoHelpers key bindings in the localization validator.
- Build with AutoHelpers `caf6de7`. Verify on Captain of Industry 0.8.9 build 638. Exercise the Sandbox placement paths in a disposable game and compare 512 machine and recipe combinations with the game’s downgrade logic.

## v0.15.3 [released]

- Fix startup on 0.8.9 by patching the original `ClearCustomSurface(Tile2iAndIndex, out bool)` overload. The new decal-preserving overload calls it, so the cut tool records pavement once.
- Build with AutoHelpers `c6b1b07`. Verified the patch target against builds 633 and 637 and loaded two 0.8.8d saves on 0.8.9, including one with KPIE.
- This technical compatibility patch retains the 0.8.8d target. Full gameplay compatibility with 0.8.9 remains to be verified.

## v0.15.2 [released]

- Sync blueprint tool preferences, the last blueprint folder, display preferences and new world defaults across PCs with Steam Cloud. The current world's tool settings stay in its save.
- Merge each setting by UTC modification time and propagate resets. Keep the per-mod switch local. First import favors a valid Cloud value over an older preference without a timestamp.
- Use the AutoHelpers shared writer and preserve other mods' entries. The optional counter experiment is excluded from normal builds.

## v0.15.1 [released]

- Identify a game launch with a GUID during settings migration, removing the need to read the game process ID and start time.

## v0.15.0 [released]

- Restore the 0–360 day range for pollution and radiation on both settings tabs. Missing upper bounds clamped edits to zero and rejected nonzero resets.

- Keep reset arrows in a dedicated margin and disable Restore defaults when no editable setting differs from its target. Place the compact Save as new world defaults button at the right end of the reset row.

- Remove the migrated external settings file only after a later game launch verifies the file, imported preferences and reset markers.

- Show assigned deliveries and pickups directly under construction progress using the storage indicator style. Hover for left-aligned quantities by material, pending reservations and a live count of distinct trucks. The player preference controls both indicators and defaults to on.

- Separate player preferences, world settings and new-world defaults. Migrate personal choices to PlayerPrefs and add per-setting resets and confirmed bulk resets.

- Remember the last blueprint folder, display formats and tool preferences across worlds. Keep overlay visibility, filters, averaging periods, legacy belts and Sandbox instant build in the save.

- Save the current world's settings as defaults for future worlds. Configure the initial pause and first save name separately. Explicit non-default choices during game setup take precedence over stored defaults.

- Change Quick replace plugs from amber to blue to distinguish pending connections from warnings.

## v0.14.0 [released]

- Add Quick replace for connectors, sorters, balancers and lifts over belts, existing buildings and construction ghosts. Check each group’s external connections and preview available, pending and incompatible ports.
- Isolate the amber preview material because the game's icon cache uses the image path alone. Ordinary belt plugs stay green regardless of which preview appears first.
- Queue replacements in the removable save cache, cancel obstructed groups independently, and group successful paste actions for undo. Sandbox Instant build applies exact rotations and reflections.
- Preserve same-type settings by physical port, respect copied settings and the copy modifier, and let players turn off symmetric normalization at blueprint capture.
- Support partial belt cuts, Shift placement, drag copies and the vanilla clipboard for cut selections. Remove the blocked move retarget button.
- Match the tier of the belt connected to the opposite side when starting a belt from a lift.

## v0.13.2 [released]

- Let Infinite zoom approach terrain or buildings under the cursor to about one meter, including below the normal camera height limit.
- Let Transport cleanup follow disconnected chains for up to 20 passes per selection, with every pass shown in the demolition preview.
- Restore every eligible transport removed by one cleanup selection with a single Undo action.
- Add an area tool for redundant transport pillars, a Sandbox point tool for forced removal, and automatic pillar pruning when capturing blueprints.
- Fix **Place all** silently skipping folder blueprints when old pillar hints made their placement bounds appear too large.
- Omit unused world-space pillar hints from elevated building configs when capturing or updating blueprints.
- Let keyboard shortcuts share Alt, Shift, or Ctrl with a modifier-only Free look binding.

## v0.13.1 [released]

- Add an independent **Cut buildings** setting. Cut moves completed buildings and player-laid pavement through normal demolition and construction, honors the Buildings, Surfaces and Decals filters, and queues unique buildings until their originals are gone.
- Cancel queued batch moves when a unique original’s demolition is canceled. A batch with only one unique building drops that building and continues with the remaining selection.
- Add a runtime API for mods with research-dependent building uniqueness. Queued moves retry on the next simulation pass when the mod withdraws a uniqueness report.
- Run Sandbox Instant build for surface clearing and paving while paused so pavement moves can finish.
- Allow Cut to select a completed building again after its previous cut was dropped and its demolition was canceled. Show why a selected building could not be cut.
- Transport cleanup shows a demolition preview with the type and count of selected entities while you drag.
- Transport cleanup includes lifts, balancers, connectors, and sorters with fewer than two connected ports.

## v0.13.0 [released]

- Store **Save as config** defaults in `ModConfigs/DesignerToolkit/BDTsettings.json`. Import customized defaults from an older installed `config.json` when available.
- Add default-on **Infinite zoom** for the scroll wheel.
- Add true cut and paste for completed buildings to **Instant build mode** in Sandbox. Cut removes the originals and records an undo entry independently of the paste. Update the tooltip and localized strings.
- Add default-on **Match transport tier** for belt and pipe routing. Use the higher tier when both ends have the same construction status, and the completed end's tier when joining it to a ghost.

## v0.12.2 [released]

- Bundle Harmony 2.4.3 with MonoMod.Core 1.3.6, which includes the Unity Mono detour fix for affected Proton configurations. Keep the version aligned across ATD, AFD, BDT, and KPIE because the game can reuse the first loaded copy.
- Restore port meshes using vanilla's visibility rule so connected belts do not show extra end caps after using the height filter.

## v0.12.1 [packaged]

- Use a single native shortcut handler for Remove products in area and route the throughput area tool through the game input controller.
- Arm transport cleanup with the native selection cursor and select disconnected belts or pipes by their overlap with the terrain selection.
- Use generic Alt, Shift, and Ctrl for default bindings while preserving saved custom bindings.
- Keep the throughput, pollution, radiation, and layout-box settings checkboxes synchronized with overlay changes.

- BDT shortcuts now respect game input handling. If a game action such as Free look mode consumes a shared modifier, BDT shortcuts using that modifier may be blocked. For example, holding Left Alt to activate Free look mode can prevent Alt-based BDT shortcuts from firing. Remap either shortcut to avoid the overlap.

## v0.12.0 [released]

- Require Captain of Industry Update 4.3 and load the mod DLL directly. Remove the pre-4.3 implementation and dual-version loader.
- Remove throughput highlights when their transport entities are demolished, including when they have already left the entity registry.
- Complete sandbox surface placement and clearing through the vanilla surface-designation loop while BDT instant build is active.
- Add a configurable default throughput averaging period and preserve existing per-entity values. Share the averaging controls across throughput, pollution, and radiation settings.
- In-game verification on 0.8.8d build 633 confirmed instant surface placement and clearing, throughput highlight cleanup on deletion, and visibility of the new averaging setting. The compact selector revision was build-verified.

## v0.11.8 [released]

- Release verification on 0.8.8a b628: dual Debug/Release builds and current/legacy compiled references pass; same-process English/Swedish/English settings reload preserves unique tabs and leaves the save unchanged. See docs/test/release-preparation-0.11.8.md for checks and limits.

- Release preparation includes the shared stable-tab/world-reset fix and completion of the pending Reservoir insights title in seven non-English locales. Live translation-preview proposals are excluded.

- Honor the optional b626 RadiationShielded prototype tag in new radiation-overlay samples, retaining earlier-build fallback and dynamic shielding contracts. Add native-protection and unprotected-inventory regressions.
- Migrate all 211 localization IDs and shortcut text to the native DesignerToolkit namespace and Portuguese/Chinese filenames, preserving translated text and shortcut preference identities. Use native loading on 0.8.8 and preserve older-game rebind/shortcut aliases. Migrate pending work-order identities without replacing its values.

## v0.11.7 [released]

- Defer reservoir discovery and cached-history restoration to the world InitState event, after the game's virtual resource index exists. Fix the initial-discovery null-reference warning on new games; add new-world, loaded-world and empty-map initialization contracts.
- Restore reservoir history arrays from the current game JSON parser's array results, while retaining support for list results; previously history values were silently skipped.

## v0.11.6 [released]

- Fix b624 mini-zipper reserve inventory in content displays, removal snapshots, selective removal and quick-return accounting; promote retained reserves when an input is emptied and retain the optional-field fallback for b622. Include plain piles explicitly alongside mixed members. Add permanent reserve lifecycle and conservation contracts.
- Move test web API startup to the game launch command; retain early AutoHelpers console mirroring for version and DLL timestamp rows.

## v0.11.5 [released]

- Release scope: technical/experimental compatibility with Captain of Industry Update 4.3 (0.8.8), retaining support for 0.8.7d. Extensive playtesting remains; successful startup and focused checks do not certify extended gameplay.

- Release preparation: owner confirms the current features and successful game/save loading on both 0.8.7d and 0.8.8. Ship one version-switching Release package with both implementations. Retain current version until public distribution is confirmed.

- Added an experimental automatic game-version selector with both 0.8.7d and 0.8.8 implementations in one installed mod. Native loader and binary-reference checks pass on both APIs; the owner subsequently confirmed game/save loading on both supported versions.

- Prepared Captain of Industry 0.8.8 (Update 4.3, build 622) API compatibility: native shortcuts, toolbar/sound controls, JSON writer and plain logistics buffers. Preserve mixed-pile members during regular/quick removal and support the new input-only mini-zipper. Debug build and all four native transport-removal fixtures pass; in-game verification remains pending. Retained older source paths for separate builds.

- Tuned Layout Box Mode for clearer model inspection: restored green vehicle-surface opacity to 5%, softened blue side walls to 5%, and reduced orange occupancy caps to 15%.
- Layout Box Mode now releases its game-specific renderer when a game ends, preventing boxes from a previous game from appearing in the next one.

## v0.11.4 [released]

- Improved Layout Box Mode visibility for vehicle surfaces and overlappable cells, with clearer translucent colors.
- Verified compatibility with Captain of Industry 0.8.7d (build 619).
- Replaced repeated entity collection scans in fuel pollution hooks with vehicle, locomotive, and battleship caches maintained from entity lifecycle events.


## v0.11.3 [released]

- Added **Top** and **Off** pillar visibility options under **HEIGHT FILTER**, allowing pillar visibility to either follow its top segment (`Top`) or hide all pillars whenever any height layer is filtered out (`Off`).
- Extended **Reservoir Insights** to support all virtual resources (including vanilla oil wells and modded reservoirs such as natural gas), dynamically styling bar charts with the product's characteristic color, adjusting chart background contrast for dark products (like crude oil), and hiding the sustainable-draw row when replenishment is not active.


## v0.11.2 [released]

- Added **Transport visibility** policy selector (`Low`, `Medium`, `High`) under **HEIGHT FILTER**, controlling whether transports require all inflection points (`Low`), a majority of inflection points (`Medium`, default), or at least one inflection point (`High`) to be at or below the threshold layer to remain visible.
- Added keybindings for stepping transport visibility: `Shift+PageUp` (towards High) and `Shift+PageDown` (towards Low).
- Added hotkey badges and tooltip clues for **Visible layers** (`[PgDn] / [PgUp]`) and **Transport visibility** (`[Shift+PgDn] / [Shift+PgUp]`).
- Added per-value tooltips to each option in the Transport visibility and Pillar visibility dropdowns.
- Persisted transport visibility mode per world via `dtkSettingsStateJson` mod cache storage and added global default in `config.json`.


## v0.11.1 [released]

- Added **Pillar visibility** setting under **HEIGHT FILTER** (`Detached` vs `Attached`), allowing support pillars to either evaluate height independently or remain visible whenever they support at least one visible transport or elevated structure.
- Persisted pillar visibility mode per world via `dtkSettingsStateJson` mod cache storage and added global default in `config.json`.


## v0.10.0 [released]

- Fixed the missing `pollution_show_solid_waste` configuration parameter and localized BDT control labels and tooltips across all supported languages.
- Fixed late localization of vanilla Controls-menu keybindings by refreshing registered BDT keybind attributes after the translation bundle is applied.
- Added optional **Pre-color pipes** behavior for empty fluid and molten pipes, using connected upstream sources and equally blending multiple resolved fluids.
- Kept vanilla transport coloring authoritative after a pipe contains products, including the normal fade from the seeded color toward the active flow state.
- Refreshed affected pipe clusters after topology, recipe, source-product, and construction changes, including while the game is paused, without changing simulation state.
- Added session-only `bdt_diagnostic_level` control with tiered debug and trace diagnostics for BDT runtime troubleshooting.
- Reorganized the settings panel under **BUILD BEHAVIORS**, grouping instant build, curvy incline belts, and pipe pre-coloring together.

## v0.11.0 [released]

- Added rich **Groundwater Reservoir Insights** tooltip to Groundwater pump inspectors with a stats icon in the Reserve status header.
- Added a 12-month rolling bar chart tracking water levels on the 1st of each month.
- Added a 10-year rolling bar chart tracking water levels on the 1st of January.
- Calculated post-year-10 steady-state max sustainable monthly draw based on the Weather difficulty setting.
- Added predictive KPIs for last year's average monthly draw, expected yearly change, and expected years remaining (with red highlight when < 10 years).
- Implemented persistent mod cache storage (`bdtGroundwaterStateJson` via `IModStateJsonStore`) for reservoir monthly/yearly ring buffers and monthly draws, preserving zero save footprint.
- Updated translations and formatting to prevent label overlap and ensure right-aligned values across localized languages.

## v0.10.1 [released]

- Fixed: Instant build mode now preserves construction pauses for buildings placed while Planning Mode is enabled; unpausing them allows instant completion.

## v0.9.1 [released]

- Added configurable pollution heatmap glow colors (`white`, `brown`, `purple`, or `#RRGGBB`) through `config.json` and the `bdt_set_pollution_glow_color` console command; the color applies to both entity highlights and screen-space halos.
- Fixed: Legacy stacker placement now rejects terrain support configurations that would exceed its post-construction collapse threshold (fix for [Discord report](https://discordapp.com/channels/803508556325584926/1403765971327389848/1403765971327389848)).
- Added a per-stacker **Alert when full** inspector toggle, enabled by default, with an orange vanilla dumping warning and the stacker-tower debounce behavior.
- Fixed: Legacy stacker full-alert preferences now persist through the declared per-save BDT state slot.

## v0.9.0 [released]

- Updated the maximum verified Captain of Industry version to `0.8.7a`.
- Fixed: Routed Blueprint Stats and recycle-bin validation text through BDT localization.
- Removed the obsolete custom hotkey editor and legacy per-setting hotkey labels; hotkeys are managed through the vanilla Controls menu via AutoHelpers.
- Refined the **Remove products in area** footer so all action buttons expand to fill the available row width.
- Fixed: Localized the dynamic Remove, Cancel, and product-total labels in the area-removal dialog.
- Added a shared regular/quick product-removal domain for transports, lifts, connectors, sorters, balancers, and explicitly registered modded entities.
- Added vanilla-style regular removal to built-in logistics entities that previously supported only quick removal; regular orders block normal input/output until their one-shot product scope is emptied or cancelled.
- Added combined inspector removal controls with live quick-removal cost and regular-order cancellation.
- Added the **Remove products in area** tool, defaulting to `Alt+Backspace`, with native overlap selection, world highlighting, entity-type toggles, graphical product totals, and live action counts.
- Added regular, quick, and cancel batch commands with live Unity affordability checks and vanilla sandbox handling.
- Persisted active regular-removal scopes through the vanilla per-mod config cache and detached runtime clearing buffers during save serialization.
- Added `ITransportProductRemovalAdapter`, `TransportProductRemovalAdapterRegistry`, and `TransportProductRemovalUi` as the explicit integration seam for compatible modded entities.
- Added full translations for the new UI across German, Spanish, Italian, Portuguese, Russian, Swedish, and Chinese.
- Verified regular and quick removal on native transports, connectors, sorters, lifts, and balancers; verified save/quit/reload restoration and safe loading after removing the mod.
- Manual limitation: explicit third-party adapter integration remains untested because no compatible external test mod is currently available.

## v0.8.13 [released]

- Added a daily-sampled **Radiation Overlay** for unsafe radioactive inventory, using the same `Calendar.NewDay` boundary as vanilla radiation accounting.
- Added radiation settings for overlay visibility, green entity glow, and a configurable `0-360` day averaging window (default `30`; `0` disables collection).
- Added local source coverage for machines, ordinary storage, flat conveyors, trucks, connectors, lifts, and other supported transport buffers; vanilla-safe reactor and radioactive-waste-storage buffers are excluded.
- Added translationless radiation labels in the `#N.D#` format and translated all new settings strings across the supported locales.
- Fixed: Radiation and pollution overlays remain visible while the BDT Mod Settings window is open.
- Fixed: Radiation screen glow is centered on the source entity rather than its label.
- Fixed: Radiation entity glow is removed when the source entity is deleted.
- Fixed: Radiation heat-map scaling uses a fixed zero baseline and scales sources against the strongest current source.
- Fixed: Right Alt keybindings no longer capture the keyboard layout's synthetic Ctrl and AltGr aliases.
- Fixed: Lazy height routing now uses the vanilla transport modifier sound when held, released, or toggled instead of the generic button click sound.

## v0.8.12 [released]

- Added localized tooltip text for the Update blueprint action across all supported languages.
- Changed the Update blueprint control to a compact icon-only button positioned immediately after the vanilla Place button.
- Refined Update blueprint spacing to match the surrounding vanilla blueprint-book controls.

## v0.8.11 [released]

- Fixed: Dot-prefixed translation metadata is excluded from runtime localization scans and release packages.
- Fixed: Blueprint operational stats remain available when the game nests construction-cost controls inside the blueprint content summary.

## v0.8.10 [released]

- Added initial game startup options controlled via `config.json`:
  - `startNewGamePaused` (`bool`, default `true`): starts new games paused at tick 0.
  - `saveGameOnFirstDayAs` (`string`, default `"Initial"`): automatically creates an initial autosave under the configured save game name when a new game is first unpaused (blank string disables).
- Improved initial autosave handling on first unpause:
  - Replaced tick-delay logic with a two-stage state machine that confirms the initial pause state before waiting for the player to unpause, ensuring all building setup performed while paused is captured at tick 0 without losing any simulation ticks.
  - Coupled `isFirstUnpausePending` flag reset directly into `beforeSave()` after state JSON serialization completes, guaranteeing `Initial.spnt` is saved to disk with `isFirstUnpausePending: true` so reloaded initial saves automatically create a new autosave (`Initial (1)`, `Initial (2)`, etc.) when unpaused.

## v0.8.9 [released]

- Fixed ground landfill pollution overlay rate calculation and tile clustering to report steady monthly emission rates and track sub-surface landfill layers across the 4-year recovery period.

## v0.8.8 [released]

- Added Ground Pollution (Solid Waste / Landfill) overlay category to BDT's pollution tools (`Show ground pollution (landfill)` setting toggle, localized strings, config store, and map overlay filtering).
- Implemented terrain landfill tile scanning and heap clustering to render pollution glow highlights and summary labels (`[Pollution(Tiles)]`, e.g. `[24.5(21)]`) for waste dumped directly on terrain.
- Added tooltip explanation for `[Pollution(Tiles)]` label formatting in setting description.
- Restored light-grey to white color interpolation for pollution overlay labels to preserve visual contrast against green/red throughput heatmaps.
- Fixed Height Routing modifier hardcoded Alt fallback so unmapping the hotkey in Controls menu properly releases the Alt key.

## v0.8.7 [released]

* Improved: Replaced the Russian translation with the reviewed community-provided localization.
- Updated startup banner logging to execute auto console mirroring and emit version and DLL timestamp during renderer initialization so it is visible in the in-game console without a duplicated `[BDT]` prefix.
- Added Transport Height-Routing Modifier (ASAP vs. Lazy height matching) allowing players to hold Alt (or click the toolbar ramp icon to toggle) while placing belts & pipes to keep them at their starting height for as long as possible before changing elevation.

## v0.8.6 [released]

- Updated max verified game version compatibility to 0.8.6b.
- Compacted pollution rate text format to `[X.X]` to clearly distinguish pollution labels from throughput labels (`X.X / min`) without language-specific prefixes.
- Adjusted pollution text font style to bold and lightened low-pollution label color to improve text legibility on dark overlay background boxes.


## v0.8.5 [released]

- Updated for compatibility with Captain of Industry Update 4.2 (v0.8.6), introducing a game API compatibility layer.
- Updated the minimum supported game version to 0.8.5.
- Rendered both primary and secondary hotkeys using native `KeyBindUi`, separated by a localized "or" label.
- Renamed layout box tool settings and hotkey label to "Toggle layout box overlay".
- Updated the pollution glow (heat map) setting to be off by default.
- Fixed Swedish translation for "items/min" to "st/min".
- Improved the mod's short description in manifest.json.


## v0.8.4 [released]
- Fixed release ZIP entry paths to use portable forward slashes, ensuring reliable extraction on Linux.
- Replaced custom TMPro-based keybind badge markup in Settings rows with the game's native `KeyBindUi` component to perfectly match the vanilla visual style.
- Updated German, Portuguese, and Swedish layout-box headings and completed other translations.


## v0.8.3 [released]

- Localized settings dropdown option labels and hotkey description tooltips:
  - Extracted and registered translation keys for height filter and throughput heatmap options (*All*, *None*, *Relative*, and *Capacity*).
  - Wired tooltips in mod settings to append native, fully localized keybind customization reminders.
- Cleaned up obsolete hotkey default configuration settings and descriptions from `config.json`.
- Merged and integrated Russian terminology improvements from PR #2 to ensure high-quality and game-accurate localizations:
  - Fixed various semantic inaccuracies and formatting issues.
  - Adjusted dropdown and tooltip phrasing for Swedish, German, Spanish, Portuguese, Italian, and Chinese.
## v0.8.2 [released]

- Added audible feedback when activating or toggling mod tools/overlays via hotkeys:
  - Fetched and initialized the vanilla `ButtonClick.prefab` UI sound from `AudioDb`.
  - Configured height filter, throughput, pollution, layout box, area selection, transport cleanup, and undo keybinds to play the standard click sound.
- Integrated mod hotkeys into the native Captain of Industry controls customization system:
  - Centralized and registered all hotkeys as native keybindings under a custom category.
  - Renamed and formatted keybind labels using sentence case (e.g., *Transport cleanup tool*, *Toggle throughput overlay*, *Toggle pollution overlay*).
  - Clarified Throughput tool keybinding description to "Activates" rather than "Toggles" the throughput area selection tool.
- Redesigned the mod settings UI to inline keybind badges onto their respective toggles and removed redundant hotkey-only rows and headings.
- Cleaned up obsolete config loading, saving, resetting, and serialization code from `BDT.Settings.cs`.
- Synchronized translation files using `translate.py` to localize the updated keybind tooltip description across Swedish, German, Spanish, Portuguese, Russian, Italian, and Chinese.
- Fixed: Applied `AutoHelpers` localization before registering the Mod Settings tab, preventing duplicate English/localized settings tabs in localized languages.
- Translated the mod name across all supported non-English locales (German, Spanish, Italian, Portuguese, Russian, Swedish, and Chinese) and polished translation consistency.

## v0.8.1 [packaged]

- Changed default pollution settings so that both the pollution overlay and the heat map (glow) are off by default.
- Added **Throughput AoE select/deselect all** checkbox to the Throughput Area Tool window:
  - Aligns vertically with the child list item checkboxes and features a horizontal separator below.
  - Toggles the display state of all selected items/groups in bulk.
  - Updates automatically when individual rows are manually checked or unchecked.
- Added screen-space label tracking for long transports (conveyors and pipes):
  - Dynamically floats the overlay text to the nearest visible segment on screen so labels stay visible while zoomed in.
  - Automatically falls back to the center tile when all segments are off-screen or the camera distance exceeds 400 meters.
- Fixed `NullReferenceException` during shutdown/unload in `HeightFilter`:
  - Added an early-out guard to `ShowAllHidden()` to safely abort restoring hidden visuals if the renderer subsystems are already disposed, eliminating shutdown warning spam.
- Fixed `Outer enumerator finished first?` multi-threading assertion in `PollutionWorldRenderer`:
  - Cached active moving entities (vehicles, locomotives, and ships) during `OnSyncUpdate` on the main thread.
  - Read from this cached snapshot list in `OnGUI()` instead of calling `GetAllEntitiesOfType<T>()` concurrently with the simulation thread.
- Fixed event unregistration assertions and warnings:
  - Tracked `SyncUpdate` registration state in `ThroughputWorldRenderer` and `PollutionWorldRenderer` to prevent calling `RemoveNonSaveable` on already unregistered callbacks.
  - Changed `PollutionManager` event unregistration to call `RemoveNonSaveable` instead of `Remove` to match its `AddNonSaveable` registration.

## v0.8.0 [released]

- Added **Batch Placing** feature for blueprint folders ("Place all" button):
  - Spawns ghosts of all direct child blueprints side-by-side in a single cursor placement.
  - Automatically wraps blueprints into multiple rows if the total width of a row exceeds **512 tiles** (the game's standard limit).
  - Automatically crops (skips) remaining blueprints in the folder if the total height of the batch grid would exceed **512 tiles**, staying safely within placement limits.
- Added **Blueprint Spacing** setting under a new `PLACE FOLDER` section in mod settings:
  - Configurable spacing parameter ranging from `0` to `12` tiles (default `6`).
  - Limits are enforced on user input and adjust buttons.
  - Fully localized in all supported languages (including Swedish).
- Added **Pollution Labels** overlay feature:
  - Renders per-entity average pollution rates (items/min) as floating world-space labels above factories, outfalls, vehicles, locomotives, and ships.
  - Labels are color-coded on a green → orange → red gradient relative to the min/max pollution across all visible entities.
  - Includes UI occlusion checks to hide labels behind active game windows/panels.
  - Togglable via hotkey; independent toggle for label text vs. entity glow.
  - Filters by pollution source type: Air, Ground, Vehicle, and Ship, each independently togglable in settings.
- Added **Pollution Heat Map** glow feature:
  - Applies `EntityHighlighter` glow to polluting entities.
  - Scaled the glow color to a pure white gradient, fading from high opacity (for heavy emitters) to transparent (for zero/low emitters).
  - Dynamically upscales the game's global glow outline radius (blur size and passes) when the overlay is active, restoring vanilla settings upon deactivation.
  - Independent toggle from the text overlay, allowing glow-only or labels-only display.
- Added pollution tracking system (`PollutionManager`) with history-based daily recording:
  - Tracks factories, outfalls (air/ground), vehicles, locomotives, and ships.
  - Configurable averaging period (days) shared with the throughput system.
  - Reworked ship tracking from stateless prediction to history-based daily recording:
    - **Main ship (BattleShip)** pollution tracked via a `FuelStatsCollector.ReportFuelUseAndDestroy` Harmony prefix that intercepts `FuelUsedBy.BattleShip` events.
    - **Cargo ships** track real fuel consumption via a `CargoShipV2.ConsumeFuel` Harmony prefix instead of stateless route-rate prediction.
    - Docked ships' average pollution decays naturally over the configured averaging period, matching vehicle and factory behavior.
    - Ship pollution history rolls over in `OnNewDay` alongside all other entity types (removed the `PollutionType.Ship` skip).
  - Fixed: 10,000× vehicle pollution scaling bug.

## v0.7.0 [released]

- Added **Undo Place Blueprint** feature (default hotkey `Ctrl+Z`):
  - Allows reverting blueprint placement, copy-paste, and force-placement (Shift-click) actions.
  - Instantly cancels placed ghosts or starts deconstruction of fully built structures (destroys immediately in sandbox mode).
  - Restores overwritten pre-existing ghosts and entities, and reverts pasted surface designations or decals.
  - History is kept purely transient (in-memory) and is not serialized into saves, satisfying the mod's save removability constraints.
- Restricted custom keybinding registration in the settings UI to allow at most one non-modifier key (trigger key) to match vanilla constraints.
- Added product buffer content display panels to the balancer (`ZipperInspector`) using reflection to read its internal input and circular output buffers.
- Added a custom Quick Remove (trashcan) button to the balancer content panel, supporting dynamic Upoints cost calculation using `QuickDeliverCostHelper`.
- Intercepted and handled `QuickRemoveFromEntityCmd` for balancers in `EntitiesCommandsProcessor` prefix patch to cleanly empty their buffers via reflection and consume the required Upoints.
- Added a **Blueprint Recycle Bin** feature:
  - Automatically copies blueprints or folders to a special root folder (default name `"Recycle Bin"`) when they are deleted or updated.
  - Replicates the item's original parent folder path inside the Recycle Bin (e.g., deleting `/Temp/ABC/MyBlueprint` moves it to `/Recycle Bin/Temp/ABC/MyBlueprint_0`).
  - Suffixes copies with `_n`, starting with `_0` (e.g. `Name_0`), to avoid collisions.
  - Suppresses the confirmation popup for deletions occurring outside the Recycle Bin folder when enabled.
  - Deletions inside the Recycle Bin folder (or nested inside it), as well as deleting the Recycle Bin folder itself, remain permanent and prompt the default confirmation.
  - Encapsulates the Recycle Bin folder name with `<color=grey>...</color>` when active, so it is rendered in grey in the blueprint book UI.
  - Added setting toggle (`Use recycle bin`) and text input field (`Folder name`) under a new `RECYCLE BIN` section in mod settings.
  - Validates folder names (non-empty, non-whitespace, <= 60 characters) and displays an error state for invalid input.
  - Dynamically renames the Recycle Bin folder in the blueprint library when the folder name setting is modified, unless a folder with the new name already exists.
  - Fully localized settings and tooltips across all supported languages (German, Spanish, Italian, Portuguese, Russian, Swedish, and Chinese).
- Changed the settings tab icon to match the blueprint book toolbar icon.
- Fixed vertical centering of the power icon and its label in the blueprint detail panel's operational cost summary.

## v0.6.2a [released]

- Added **Layout Box Visualization Mode** (default hotkey `Alt-B`):
  - Renders building grid clearance / occupancy bounding boxes in 3D.
  - Separates side walls (transparent light blue) and roof caps (more opaque vibrant amber/yellow) to clearly highlight vertical clearance levels.
  - Custom manually-built unit cube mesh avoiding external asset reliance.
  - Optimized rendering using entity-level camera distance culling (350 meters) to keep CPU overhead and C# DrawMesh calls minimal.
  - Rebuilds cache reactively on entity addition/removal, causing zero garbage collection allocations in `Update()`.
  - Fully integrated setting toggle and `Alt-B` hotkey in `BDT.Settings.cs` and keybindings list.
  - Wired up settings state and hotkey persistence to JSON saves and global config.
  - Fully localized settings and descriptions across German, Spanish, Italian, Portuguese, Russian, Swedish, and Chinese.

## v0.6.2 [released]

- Added entity glowing effects reflecting the current heatmap color logic when the throughput overlay is active
- Added independent toggles for the heatmap glow and the text overlays
- Clamped and restricted the averaging period text input to numeric values (1-360) in the Bulk AoE Tool Window
- Updated localizations across all supported languages for the new glow toggles

## v0.6.1 | 2026-06-13

- Fixed Throughput Limiter/Monitor inspector panel disappearing when changing maps/saves without restarting the game
- Fixed negative/zero throughput display values due to incorrect patch execution order

## v0.6.0 [packaged]

- Left-aligned "Set averaging period" and right-aligned "days" unit label and numeric input controls in the Throughput AoE tool window
- Styled the averaging days input textfield in the Throughput AoE tool window to use the segmented LCD number style (display font and background)
- Updated: translated all remaining untranslated keys across German, Spanish, Italian, Portuguese, Russian, Swedish, and Chinese localization files
- Changed: set default throughput heatmap mode to Capacity

## v0.5.0a [released]


- Upgraded **Throughput Limiter** UI: the input field now uses the game's LCD display font styling
- Added `+` and `-` buttons to the Throughput Limiter UI, supporting `Shift` (5x) and `Control` (10x) step modifiers
- Restricted the Throughput Limiter UI controls to **sandbox mode only** (with a tooltip explaining this in standard games)
- Merged the Throughput Limiter and Throughput Monitor into a consolidated **Throughput** inspector panel
- Added **Throughput heat-map** settings with `Relative` and `Capacity` modes
- Added **Colorblind-friendly colors** option (Blue-Yellow-Red) with a descriptive tooltip
- Added **Show throughput as percent** option to render overlays as a percentage of maximum capacity
- Implemented **UI occlusion checks** using raycasts to hide throughput labels rendered behind active UI windows/panels
- Optimized occlusion check performance by caching visual element panels once per frame, preventing Factory rendering lag
- Added a pulsing neon red-orange **bottleneck glow border** behind overlay text for entities running at >98% capacity
- Extended throughput monitoring and inspector UI to sandbox sources and sinks
- Implemented **Throughput Area Tool** (defaults to `LeftShift + LeftAlt + T`) to click/drag and select an area of entities
- Added a **Simplified Bulk Configuration Window** for the AoE tool:
  - Collapses multiple tiers of selected entities (e.g. Flat lift I, II, III) into single, summarized checklist entries
  - List checkboxes directly toggle throughput display visibility for all entities in that category instantly
  - Inline Set Days controls and a non-closing "Apply" button allow configuring averaging days iteratively
- Mitigated hotkey conflicts by requiring exclusive modifiers for key detection, preventing `Shift-Alt-T` from triggering the `Alt-T` display toggle
- Automatically activates the throughput overlay display when the AoE tool window is used
- Reordered throughput inspector fields to right-align numeric input controls flush with the right edge
- Localized all new strings and fully updated Russian translations (`translations/ru.json`)

## v0.5.0 [released]

- Added **Throughput Limiter** feature: allows setting a custom max throughput (items/min) on any transport, source, or sink via the entity inspector

- Added **Legacy Belt Configurations** setting: when enabled, bypasses the pathfinder and construction-helper constraints that normally prevent a belt from both turning and changing height on the same tile
  - Harmony transpiler on `TransportPathFinder.tryGetStepCost`: replaces `RelTile2i.IsParallelTo` calls with a hook that returns `true` when the setting is on, suppressing the "no turn while ramping" IL guards
  - Prefix on `TransportPathFinder.InitPathFinding`: strips `StartMustBeFlat` / `GoalMustBeFlat` / `BanStartRampsInX` / `BanStartRampsInY` flags and clears `BannedStartDirections`, so the pathfinder allows ramp steps in any direction at the start and goal nodes
  - Postfix on `TransportPathFinder.InitPathFinding` and `ChangeGoal`: force-clears `m_startMustBeFlat`, `m_goalMustBeFlat`, `m_startMustNotHavePerpendicularRamp`, and `m_goalMustNotHavePerpendicularRamp` after the port-scanning loop sets them
  - Transpiler on `TransportsConstructionHelper.CanChangeDirectionOf`: intercepts `ldfld Tile3i.Z` instructions (not `call get_Z` — Z is a public field) and inserts a hook returning 0 when enabled, suppressing the "only reverse is allowed when extending a ramp" guard
- Confirmed working in-game: single-tile belts can now both turn and ramp simultaneously when the setting is enabled
- Renamed feature from `AllowShortCurvyBelts` to `LegacyBeltConfigurations` (file, class, property, config key, state-blob key, and loc strings)


## v0.4.0 [released]

- Added height filter rendering and controls for transports, transport pillars, and layout entities (such as sorters, zippers, mini-zippers, and lifts) to filter visibility from levels 0 (underground only) to 6 (all)
- Added default hotkeys `PageUp` (increase visibility level) and `PageDown` (decrease visibility level)
- Fixed height filter system to safely run inside SyncUpdate instead of InputUpdate, resolving race conditions and "Dictionary changed during iteration" exceptions in the simulation thread
- Fixed pillar rendering filtering by deferring the initial height filter application by 5 rendering frames, ensuring the game's TransportPillarsRenderer has initialized RendererData on first load
- Refined pillar show/hide logic to handle cases where game updates regenerate transport pillars
- Synced updated translation keys and English fallbacks into all language files, with Swedish translations added for the new height filter settings
- Removed unused/stale translation keys from `en.json`, `sv.json`, and other locale files
- Added player and developer documentation for the height filter feature


## v0.3.1 [released]

- Removed obsolete area upgrade hotkeys from config.json
- Synced updated translation keys and English fallbacks into all language files
- Fixed settings save default failure ("Save failed: Invalid path") by using Manifest.RootDirectoryPath instead of Assembly.Location for config.json resolution
- Fixed settings save default validation logic (Regex.IsMatch) to successfully write configuration file even if values match currently stored defaults
- Updated and translated the "Restore defaults" tooltip note across all 8 language files to refer to the "Save as config" button and config.json

## v0.3.0 [packaged]

- Renamed the mod identity around Blueprint Designer's Toolkit (BDT)
- Added a BDT-native instant build mode based on Mori's Utilities++ source
- Moved imported Utilities++ source to `imports/UtilitiesPlusPlusImport` as non-compiled reference material
- Added `instant_build_mode` config default and per-save BDT settings-state persistence
- Added a BDT settings toggle for Instant build mode under INSTANT BUILD
- Added a non-saveable sim-loop subscriber that scans static entities and finishes in-progress construction/deconstruction when instant build mode is enabled
- Kept the implementation typed against current CoI construction APIs instead of reflecting over `ConstructionManager` private dictionaries
- Added insta-build suppression when instant build mode is enabled, matching the Utilities++ behavior
- Added dev and player docs for the instant build mode integration
- Added translation keys for the new settings UI, with English fallback strings in non-English locales
- Removed custom Area Upgrade Tool and integrated its instant-finish logic into `InstantBuildMode` to natively support the game's upgrade tool
- Deferred translations for the area upgrade/downgrade tool until the English interaction is polished
- Added a transport cleanup tool with default hotkey (`Alt+Del`), red drag/highlight preview, and sim-loop removal of disconnected belt/pipe segments
- Deferred translations for the transport cleanup tool until the English interaction is polished
- Moved tool hotkeys into BDT config/mod settings, with vanilla-style primary/secondary keybinding fields and the previous shortcuts kept as defaults
- Widened the BDT settings layout and shortened keybinding labels so primary/secondary hotkey fields fit cleanly
- Updated the shared Mod Settings window to reopen on the last active mod tab during the current runtime session
- Corrected boolean config defaults to use documented `true`/`false` values instead of integer flags
- Verified `dotnet build DesignerToolkit.sln -c Debug --no-restore` succeeds; normal restore remains blocked locally by a NuGet temp lock
- Rephrased the sandbox warning for Instant Build Mode to a British derogatory expression

## v0.2.0a [packaged]

- Added **Restore defaults** and **Save as global** buttons to Designer Toolkit's Mod Settings tab
- Added **Markdown number format** setting with Auto, English separators, and Local separators modes
- Fixed Markdown **Both** language mode so it does not duplicate English output when the current game language is English
- Fixed Markdown export so products and entities with identical display names no longer have their stats merged internally
- Rebuilt Designer Toolkit with the updated AutoHelpers Mod Settings icon handoff so tab icons render through the shared settings window
- Changed Markdown export to use vanilla game translations for workers, electricity, and computing, removing duplicate Designer Toolkit translation entries
