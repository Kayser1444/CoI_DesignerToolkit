# Blueprint placement

See the [player guide](../../player/blueprint-placement.md), [placement glossary](../../../CONTEXT.md#blueprint-placement) and [verification record](../../test/blueprint-placement.md).

## Placement tools

| Placement source | Nudge mode | Snap-to-present |
|---|---|---|
| Saved blueprints | Yes | Yes |
| Copy and paste | Yes | Yes |
| Cut and paste, including BDT's Cut buildings | Yes | Yes |
| Clipboard history | Yes | Yes |
| Individual buildings from the construction menu with single-stage placement | Yes | No |
| Lifts in blueprints and copied lifts with a predetermined height | Yes | Yes |
| Multi-stage placement, including standalone lift height selection | No | No |
| Blueprint deconstruction | No | No |
| Standalone surface markings and decals | No | No |

A player can nudge a building selected from the construction menu to position it precisely. The building inspector already supports upgrading an individual building. Opening the construction menu leaves the world's Snap-to-present setting unchanged.

The placement source determines whether Snap-to-present is available. A single building copied, cut or loaded from a blueprint remains eligible, including when recalled from clipboard history. The number of buildings in the preview does not change eligibility.

To check this, enable Snap-to-present and select an assembler from the construction menu. Verify that only nudging is available. Copy the same assembler, cut it, load a blueprint containing only that assembler and recall a single-building copy from history. Verify that each of these previews offers both controls.

## Multi-stage placement

Leave vanilla in control whenever placement requires separate steps, such as setting a lift's base and then its height. Neither nudge mode nor Snap-to-present intervenes in those steps. Preserve vanilla port snapping, height adjustment, confirmation and cancellation. The world's Snap-to-present setting stays unchanged.

A lift included in a blueprint moves with the whole preview. A copied lift pasted at its predetermined height also supports both tools. Left Ctrl enters vanilla height selection while the copied lift follows the cursor. Once fixed, the lift keeps its height and Ctrl selects the nudge distance, including between repeats. Releasing the preview restores vanilla lift input.

To check this, place a lift from the construction menu. Set its base, adjust the height, right-click to return to the first step and finish placement without an extra confirmation click. Copy a lift and verify that ordinary paste can snap and nudge it while retaining its height. Repeat with Left Ctrl and verify that vanilla handles height selection. Finally, snap and nudge a blueprint containing a lift and connected conveyors. Check that the entire assembly moves together.

## Placement shortcuts

Players can rebind Snap-to-present and nudge mode independently in the game's keybinding settings. J and K throughout this document refer to the default bindings. The toolbar shows the current bindings.

| Active placement tool | Snap-to-present (J) | Nudge mode (K) |
|---|---|---|
| Blueprint or clipboard, including a single copied building | Toggle snapping | Toggle nudge mode |
| Single-stage building from the construction menu | Leave to the normal binding | Toggle nudge mode |
| Multi-stage placement or any other unsupported tool | Leave to the normal binding | Leave to the normal binding |

Give each placement shortcut priority only while the corresponding control is available. Consume the keypress once so another tool cannot also activate. During provisional placement, J remains available because it still changes the world setting even while snapping is suspended.

To check this with ATD installed, press J while pasting a blueprint. Verify that snapping changes and Farmland stays closed. Try J during ordinary construction menu placement and K during a terrain designation to verify that ATD retains its normal shortcuts. Rebind J and K one at a time in BDT. Verify that the toolbar updates, the other binding stays unchanged and BDT stops intercepting the previous key. Repeat the placement checks with BDT alone.

## Placement sessions and saved worlds

Snap-to-present is a world setting. Its toggle survives closing the placement tool, switching tools and selecting another blueprint. Saving and loading a world restores that world's toggle, even after restarting the game. Temporary suspension during nudging or dragging leaves the saved choice intact.

Snap-to-present ships off. Existing saves without a recorded value start with it off. New worlds use the player's **New world defaults**. The **World settings** entry and the J shortcut control the same value. Pressing J updates the current world immediately and leaves the defaults for future worlds unchanged.

Every new placement session starts with nudge mode off. Placing another copy with Shift continues the same session. Neither nudge mode nor a provisional preview is restored from a save.

To check this, enable snapping in a design world and save while a preview is fixed. Load a second world saved with snapping disabled, then reload the design world. Check that each world restores its own toggle and that the first placement in both starts in regular mode.

## Switching clipboard history

Switching to another clipboard entry continues the placement session. Release any provisional placement without issuing construction orders. Keep nudge mode in its current state. Clear the previous placement summary and any suspension of vertical snapping. The new preview follows the cursor and Snap-to-present resumes if enabled. Attempting to move past either end of the history leaves the current preview unchanged.

To check this, enable Snap-to-present and nudge mode, adjust elevation manually and fix the preview. Switch to a different clipboard entry. Verify that nothing was placed, the old summary disappears and the new preview can snap horizontally and vertically. A single click should fix the new preview. At the end of the history, try to advance again and check that the preview stays fixed.

## Entering and leaving nudge mode

K and the nudge mode toolbar button have identical behaviour. In regular placement, either turns on nudge mode with the preview still following the cursor. In nudge mode, either returns to regular placement, even after provisional placement. Right-click and Escape also exit nudge mode.

Exiting nudge mode releases any fixed preview and keeps the blueprint or building in hand. The preview follows the cursor again. Exiting issues no construction orders and preserves the Snap-to-present toggle.

To check both controls, enter with K and exit with the button before fixing the preview. Then enter with the button, fix the preview, nudge it and press K. Check that the preview follows the cursor and nothing was placed.

## Provisional placement and confirmation

In nudge mode, the first left click fixes the preview at its displayed position, even if every building is obstructed. Shift has no effect on this click. No construction orders or ghosts are created.

The player can adjust the fixed preview by whole tiles. The next left click requests actual placement. Vanilla placement rules and Shift overrides apply at confirmation. If the game rejects placement, the preview stays fixed for further adjustment.

To check this behaviour, start with a blueprint two tiles out of alignment over an existing production line. Try the first click both with and without Shift. Both should fix the same preview. Release Shift and confirm while obstructed. The game should still require any applicable override. Nudge into alignment and confirm again.

## Confirming after moving the camera

Clicks on UI controls, including the placement summary, never confirm placement. A click that starts on a control and ends over the world must also leave construction untouched.

When any part of the provisional preview is on screen, a left click anywhere in the game world requests confirmation at the locked anchor. The anchor itself may be off screen. Apply the usual validation and Shift rules.

When the entire preview is off screen, a left click or Shift-click in the game world only recentres the camera on the locked anchor. Keep the preview fixed, discard that click and require a fresh click to confirm. The camera can return to the anchor while validation is still pending.

To check this, cycle to an item near the edge of a large blueprint. Verify that clicking the summary moves only the camera and that a world click can confirm while the anchor is out of view. Repeat with the whole preview off screen and Shift held. Check that the first world click recentres the camera without issuing orders. Release Shift and confirm that the next click uses the current modifier state.

## Confirmation while validation is pending

Allow provisional placement and further adjustments immediately, even while vanilla is checking the preview. For both left-click and Shift-click confirmation, wait for all required validation results to reflect the current preview. Results from an earlier position, elevation, orientation or building tier cannot authorize placement.

If the player tries to confirm too early, briefly show **Checking placement…** and keep the preview fixed and adjustable. Discard that click. Once the results arrive, refresh the summary and require a new confirmation click. Use the Shift state of that new click.

To check this, nudge a large blueprint into a conflict and immediately try to confirm with Shift while validation is pending. Release Shift, nudge again and let validation finish. Verify that no orders were issued, the summary describes the latest position and a fresh click without Shift cannot override a remaining conflict. Repeat with an early ordinary click and a clear final position. Construction should still wait for a fresh click.

## Placement summary

While the preview is provisionally placed, show three independently clickable counts in the toolbar. Use the current vanilla validation results and replacement confirmation requirements. Keep the green indicator visible even when there are no conflicts. Hide the summary when the preview is released.

| Indicator | Items counted |
|---|---|
| Red | Items the game would skip even if the player confirmed the rest with Shift |
| Yellow | Items requiring explicit Shift confirmation, including overridable validation errors and valid replacements that require consent |
| Green | Entities that match or successfully connect to existing buildings, transports or ghosts without requiring confirmation. Matches include identical structures, compatible upgrades and equivalent rotations or flips |

Count each previewed entity once, even if several ports connect or the entity both matches and connects. Red takes precedence over yellow, and yellow over green. A valid replacement can be yellow without being a placement conflict. Preserve vanilla confirmation requirements and leave pending checks unclassified until their results arrive.

A new entity qualifies for green when at least one of its ports would successfully connect to existing infrastructure. Connections entirely within the preview do not count. Leave new construction with no match or external connection out of green. Check the positions, directions and roles of connections before treating two orientations as equivalent.

Each indicator cycles through its own items. The first click centres the camera on the first item in that category. Subsequent clicks advance through that category and wrap to the first item. Switching categories preserves the position in each cycle. Keep the preview fixed throughout. Refresh the counts and their lists when validation updates after a nudge, rotation, flip or elevation change.

When cycling to a validation error, show the selected item's localized validation message. For yellow items, distinguish an error that Shift can override from a valid replacement that needs confirmation. For the latter, show the game's applicable replacement or move message for that item. When cycling to a green entity with an external connection, centre the camera on the previewed entity and identify the successful connection.

Check a mixed preview with two blocked items far apart, one overridable error, a valid replacement requiring confirmation, a compatible upgrade and an equivalent mirrored building that both need no confirmation, and a new building on empty ground. Expect two red, two yellow and two green. Click red, yellow, red, yellow and green. Verify that each cycle advances independently, that the two yellow messages explain different reasons for Shift, and that only the camera moves. Clear the red and yellow items and check that green remains visible. Repeat with a flip that exchanges input and output roles to make sure visual symmetry alone never establishes equivalence.

Check an extension with three new conveyors that each connect to an existing endpoint and one new building that connects through several ports. Expect four green entries and four camera stops. Include a connection to a ghost and an additional entity connected only within the preview. Verify that the ghost connection qualifies and the internal one adds no entry. If the building requires Shift, expect three green and one yellow. If the game would skip it even with Shift, expect three green and one red.

## Rotation and flipping

During provisional placement, rotate and flip around the current locked placement anchor, including any nudges already made. Preserve vanilla rotation and flip rules, including the alternate flip axis and restrictions on which previews can flip. The pointer position has no influence on the pivot. Refresh collision indicators after each transformation. The preview stays fixed and Snap-to-present stays suspended.

To check this, provisionally place an asymmetric blueprint, nudge it one tile and move the pointer to the far end. Rotate and flip it. Verify that the pivot stays at the nudged anchor and that buildings, transports, surfaces and decals transform together. Confirm that taking the pointer away leaves the preview in place.

## Switching building tiers

When vanilla allows a single building to switch tiers, keep its provisional placement at the current nudged anchor. Preserve its elevation, rotation and reflection wherever the new tier supports them. Keep Snap-to-present suspended. Refresh the collision indicators and placement summary for the new tier. If the new footprint introduces a conflict, leave the preview fixed so the player can inspect and nudge it.

To check this, fix a single building, nudge it and move the pointer away. Switch to another unlocked tier and back. Verify that the anchor stays fixed, supported adjustments survive and the summary reflects the displayed tier. Repeat where the new tier would be obstructed and verify that the player can nudge it clear before confirming.

## Elevation during provisional placement

Horizontal nudges preserve the preview's absolute elevation, even when the terrain under the anchor changes height. Moving the pointer over higher or lower ground leaves the preview in place. Q and E use vanilla's elevation controls and restrictions, including five-level steps with Shift-Q and Shift-E where supported. Further horizontal nudges preserve the adjusted elevation. Collision indicators follow the preview's actual position.

To check this, fix a preview at +5 and nudge the anchor across a cliff onto terrain at +2. Verify that the preview remains at +5. Use an allowed elevation adjustment and nudge back across the edge. Verify that the new elevation holds in both directions.

## Nudge direction

A plain nudge moves the provisional preview one terrain tile along the cardinal direction closest to the requested screen direction. Shift and Ctrl move 4 and 16 tiles by default. The two distances are independent player preferences (1–64 tiles). Either side of the keyboard works. Ctrl takes priority if both are held. Apply the whole offset to the current anchor in one move. Reject a step outside the map instead of shortening it. Turning the camera changes the mapping. Rotating or flipping the blueprint leaves the mapping unchanged. Near a diagonal view, keep the current mapping within a small angular tolerance to avoid rapid switching. The first version omits on-screen direction arrows.

To check this, nudge right, turn the camera a quarter turn and nudge right again. The two steps should follow perpendicular grid axes and both should move toward the right side of the screen. Rotate the blueprint and check that the next rightward nudge follows the same axis as the second.

## Nudge keys and camera movement

The four nudge directions default to the arrow keys. Players can rebind each direction independently in the game's keybinding settings.

Only a provisionally placed preview gives the configured nudge keys priority over camera movement. While the preview follows the cursor, including before the first click in nudge mode, camera bindings work normally. Camera controls on other keys and mouse controls remain available throughout. When the preview is released, camera controls resume on all keys.

To check this, rebind nudge left to A and leave the other directions unchanged. With the preview fixed, A should nudge once on a tap while the left arrow pans the camera. After exiting nudge mode or starting the next copy with Shift, both keys should pan again.

## Holding a nudge key

A keypress moves the preview one step immediately. Holding the key starts repetition after 400 ms at 8 steps per second, one step every 125 ms. Read the current modifiers on each step. A modifier change alone leaves the anchor and repeat timer untouched. Releasing the key stops repetition immediately. Discard missed repeats during frame drops so the preview never jumps to catch up. Keep these initial timings as internal constants and tune them during gameplay testing if needed.

Check that a brief tap produces exactly one step. Hold a key while moving a large blueprint and verify that a slow frame causes no burst of extra steps and that no movement continues after release.

## Repeated placement

After a successful Shift-click confirmation in nudge mode, the next copy follows the cursor in nudge mode. The next left click fixes that copy provisionally. A failed confirmation leaves the current copy fixed.

Snap-to-present resumes for the next copy if enabled. The last placement is eligible immediately, including its construction ghosts. With the pointer still over that placement, the next preview may snap straight back onto it.

To check this, confirm with Shift held and keep the pointer still. Verify that the new preview can align with the freshly placed ghosts. Move to a second site and click once. The second preview should stay fixed for adjustment without placing another copy or requiring another press of K.

## Snap-to-present toolbar feedback

The button's selected state reflects the world setting. Its icon shows whether Snap-to-present is actively holding an alignment.

| State | Toolbar appearance |
|---|---|
| Off | Unselected button |
| Enabled, searching | Selected button with an open magnet |
| Enabled, matched | Selected button with a thin bridge and turquoise fill rising from the bottom |

The fill represents the fraction of preview buildings and transports aligned or connected at the displayed anchor. Count each preview item once, including a tier upgrade or an item with several compatible ports. Show the exact fraction in the tooltip. Keep a sliver visible for a single connection and reserve a full magnet for complete coverage. Distance, obstruction penalties and the preference for a held anchor affect candidate selection only.

Keep using the last synchronized snapshot while a refresh is pending. When the pointer crosses the snapshot margin, retain the current anchor only if it still meets the usual range and connection rules. Reassess all candidates at the next synchronized refresh. Rotation, reflection and a different clipboard entry invalidate the old layout.

Show the connected magnet even when the preview already lines up exactly and the displacement is zero. It indicates alignment only. A matching position can still have placement conflicts. Use the same feedback in regular placement and while following the cursor in nudge mode. When snapping is suspended, keep the button selected if enabled and use the open magnet. Avoid extra floating text and animations.

To check this, start with snapping off over empty ground. Press J and verify that the button becomes selected with an open magnet. Move onto an exact match and verify that the magnet connects without the preview moving. Move one tile away while the same match holds, then move out of range. The magnet should stay connected until the match releases. Repeat in nudge mode and check that fixing a matched preview returns the selected button to the open magnet.

## Snap-to-present search range

While the preview follows the cursor, search up to four tiles in either horizontal direction and two levels above or below the unsnapped preview. Use the position vanilla would show without snapping as the search centre so successive matches cannot pull the preview farther away. Respect vanilla placement height restrictions.

Prefer the current elevation unless another level offers a significantly better match. Snap-to-present moves the preview without rotating or flipping it. The player controls orientation.

To check this, start at +3 beside comparable conveyor layouts at +3 and +4. The preview should favour +3. Make the +4 layout a substantially better match and verify that snapping can select it. A match at +6 must remain out of range. Verify that the preview retains its rotation and reflection throughout.

## Structural alignment and obstructions

Prefer the alignment that best matches the existing layout. Matching buildings, compatible upgrades and aligned transport connections provide positive evidence. Apply a proportional penalty for obstructions. Empty ground adds no evidence. If no candidate provides a convincing match, let the preview follow the cursor.

A strong match can expose a conflict the player needs to resolve. Keep that alignment visible when a weaker, fully buildable alternative would misalign the intended upgrade. Preserve vanilla collision feedback, placement restrictions and confirmation rules.

To check this, place a later stage over a factory where 24 buildings, eight upgrades and 12 transport connections line up but one pipe blocks the expansion. Compare it with a nearby unobstructed position matching only two buildings and one connection. The preview should align with the factory and show the conflict. Check that the normal placement restrictions still apply.

## Snapping extensions to connections

Snap-to-present can align an extension using compatible connections alone, even when no buildings overlap. Several matching connections provide stronger evidence. A single compatible connection can suffice when the preview needs only a small adjustment from the cursor position. Use the same scoring for extensions and upgrades.

Check transport type, flow direction, elevation and port compatibility at the proposed alignment. Nearby structures that cannot connect provide no evidence for an extension.

To check this, position a new smelting module beside three exposed conveyor ends. Verify that it snaps into alignment without overlapping the existing factory. Repeat with just one compatible connection close to alignment. Reverse that conveyor and check that proximity alone no longer attracts the preview.

## Matching implementation

During the synchronized game update, BDT collects building anchors, whole transport paths and exposed ports around the preview. It groups features into eight-tile blocks. A six-tile margin beyond the four-tile search range lets nearby cursor positions use the same snapshot. A change to the layout, orientation, static entities or port connections invalidates the corresponding data.

Each compatible pair votes for a world position of the placement anchor. Identical buildings contribute five points, other tiers in the same family four, matching transport paths three and compatible connections two. One connection alone attracts the cursor within one tile on either horizontal axis at the current elevation. Only exposed ports count. An entity with several connections can contribute several votes and still appears just once in the placement summary.

For each cursor position, inspect up to 405 offsets (9 × 9 × 5), including zero. The obstruction estimate samples the first occupied tile of each building and the start of each transport. A different family at that point costs 1.25 points, up to 45% of the evidence for that position. Horizontal distance and changes of level reduce the score. The current match gets a 12% bonus while in range. The full vanilla validation for the displayed preview determines placement and the summary.

The matching code is in [PlacementMatch](../../../src/BDT.PlacementMatch.cs) and [PlacementRules](../../../src/BDT.PlacementRules.cs). The player controls and input handling are in [PlacementSession](../../../src/BDT.PlacementSession.cs). See [placement verification](../../test/blueprint-placement.md) for measurements and test limitations.

During gameplay testing, compare frame times with snapping on and off while sweeping a large blueprint across a dense factory. Check for jumps between repeated layouts, a missed single-port extension, stale matches after removal and delayed recognition of freshly placed ghosts.

## Snap stability

Acquire a good match as soon as it is available. Use hysteresis to keep the current alignment while alternatives are nearly equivalent. Switch when another alignment is clearly better or the cursor moves sufficiently closer to a comparable match. Release the current alignment immediately if it moves outside the search range. Apply changes without a delay or movement animation.

Tune scoring thresholds during gameplay tests. Keep the search centred on the unsnapped preview.

To check this, move a blueprint between two identical production lines six tiles apart. Small movements around the midpoint should leave the current alignment steady. Moving clearly toward the other line should switch the preview once. Repeat in the opposite direction and check that moving out of range releases the match immediately.

## Manual elevation and snapping

Q and E adjust from the elevation the player sees, including any vertical snap already applied. A manual elevation adjustment suspends vertical snapping for the current placement. Horizontal snapping remains available while Snap-to-present is on and the preview follows the cursor.

The next placement instance, including a repeated copy after Shift-click, clears the vertical suspension. Toggling Snap-to-present off and back on also clears it. Neither action lets snapping move a provisionally fixed preview.

To check this, start with a preview at +3 that snaps to +4. Press E where allowed. The preview should rise to +5. Move across nearby matches on level ground and check that horizontal alignment still works without dropping back to +4. Verify both ways of restoring vertical snapping.

## Snap-to-present during nudging

When enabled, Snap-to-present assists cursor movement until provisional placement. The first click fixes the displayed position and suspends snapping without changing the toggle. Each nudge moves the preview by the selected distance without snapping it to a new target. Snapping stays suspended if confirmation fails.

While the preview is fixed, J still toggles Snap-to-present. The world setting and toolbar button update immediately. The preview stays put. The button's tooltip explains that snapping is temporarily suspended during provisional placement. When the preview follows the cursor again, snapping uses the latest toggle state.

To check this, fix a preview one tile away from a match. Toggle J on and off and verify that the preview stays fixed while the toolbar and world setting change together. With snapping off, exit nudge mode and verify that the preview follows the cursor freely.

To check this, provisionally place a snapped blueprint and nudge it one tile away from a strong match. Move the camera and wait for the preview to refresh. The preview should stay where the player put it. Exit nudge mode with Escape or right-click and check that snapping works again without another toggle.

## Drag placement

Nudge mode handles one blueprint instance at a time. Pressing the left mouse button fixes the provisional preview immediately. Holding the button and moving the mouse cannot create additional copies, even with Shift held. Releasing that first press does not confirm placement.

Regular placement retains vanilla dragging with Snap-to-present on or off. Only the first instance can snap. When the drag starts, the displayed position becomes the origin and snapping pauses. Measure drag distance from the pointer position at the start of the drag so the initial snap offset cannot create extra copies. Vanilla controls the direction, spacing, overlap and number of copies in the line or grid. Snapping resumes when the drag ends if the toggle is on.

To check the origin, start a drag with the preview snapped several tiles away from the pointer. Hold the pointer still and check that only one instance appears. Drag past another potential match and verify that the origin stays fixed and the copies retain their spacing. Check that the next free preview can snap again.

To check this, drag the same blueprint with and without Shift in each mode. Nudge mode should keep a single provisional preview. Regular placement should respect the player's vanilla drag settings.
