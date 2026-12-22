# Blueprint placement verification

Tested with Captain of Industry 0.8.9 build 638, BDT 0.16.2 Debug and
ATD 0.14.2. The managed test game loaded the paused ATD test 2 world at
tick 224779. The last session reported the BDT DLL timestamp 2026-12-20
15:48:32 in the game log.

## Offline

Both Debug and Release compiled with no warnings or errors. Release used
`-p:SkipModDeployment=true` to leave the tested Debug build in place.
The [Update 4.3 contracts](../../tools/Update43Contracts/README.md)
and `tools/validate-config-and-localization.ps1` passed. The latter checks
hotkey entries and key parity across nine locales. The live game used English.

## Paused game

With no placement tool active, run `bdt_placement_fixture` in a Debug
build. This exercise needs a constructed building with ports, a nearby
second building and a transport with a free horizontal output. It reuses
the history controller's placer, skips adding to history and restores
the snap setting in the cleanup path. Look for `Placement fixture OK`
in the game log. The fixture never confirms a construction order.

Two consecutive runs passed in the last session. Both covered the following.

- Construction menu and clipboard eligibility for a single building.
- Exact and one-tile alignment, the connected magnet and a green identity.
- Configured nudge and snap keys through the game's input manager, with a
  fixed anchor across a toggle and rotation.
- A stationary drag at the snapped origin, cancellation and repeated placement
  state after releasing Shift. The fixture exercises the command completion
  path directly.
- A group of 34 buildings. Moving the group invalidated the previous check.
  After the move the summary showed 20 skipped, one requiring confirmation
  and zero matched. Ordinary new placements contribute no count.
- An extension at an existing transport endpoint and one external connection
  for the previewed entity.
- A replacement clipboard entry and cleanup on deactivation.

| Run | Mean of 5 snapshot rebuilds | Mean of 1,000 cursor lookups |
|---|---:|---:|
| 1 | 1.298 ms | 3.64 µs |
| 2 | 1.455 ms | 4.20 µs |

The measurements isolate the matcher. The cursor sweep varied the horizontal
offset from −4 to +4. Actual rendering and game validation add work each frame.

## Placement toolbar dividers

The follow-up fixture passed on build 638 with the BDT Debug DLL stamped
2026-12-20 17:45:40. It checked the native divider visibility between
successive visible controls in construction and clipboard placement,
during provisional placement and after a clipboard switch. Hidden controls
and the last visible button had no trailing divider.

## Snap-to-present magnet

Two runs passed on build 638 with the Debug DLL logged at 2026-12-20
18:56:08. A copied building kept a full magnet when the pointer crossed
the snapshot margin and during a simulated world change between updates.
The magnet cleared on drag and provisional placement. A single transport
connecting to an open endpoint filled the magnet.

The 34-building copy matched all 34 items over its source. At that anchor
the fixture injected two port votes for one item and checked for one
count and a partial fill. Adding a second item changed the count to two.
Rebuilding from the world restored the full magnet. Mean snapshot rebuilds
took 1.029 and 1.047 ms, with 3.10 and 3.05 µs per cursor lookup.

The fixture checks the values sent to the icon. For a visual check, sweep
a staged blueprint across the previous stage at normal game speed. Check
that a weak match shows a sliver, a half match fills about half the magnet
and the fill stays steady while the same items remain aligned.

## Shift and Ctrl steps in 0.17.1

Two runs of `bdt_placement_fixture` passed on 0.8.9 build 638 in the
paused ATD test 2 world at tick 224779. The log reported the Debug DLL
timestamp 2026-12-21 19:30:11. The fixture supplied key states to the
game's shortcuts manager and advanced the repeat deadline directly.

- A plain tap moved one tile. Shift moved four. On a held direction,
  adding Ctrl moved sixteen tiles and releasing both modifiers moved one.
- Nudging back with the opposite keys returned the preview to the original
  anchor and elevation. Snap stayed suspended and no confirmation was queued.
- A copied lift allowed height selection before and after the lock.
  A Ctrl nudge moved the fixed lift by sixteen tiles at its copied height.

The offline preference tests also covered 5 and 10 tiles, invalid values,
Ctrl priority, both sides of the keyboard and independent resets. Both
builds compiled cleanly. All nine language files matched the 326 exported
IDs and formatted both step sizes. The live game used English.

For a hands-on check, hold an arrow and change modifiers without releasing
it. Verify the 400 ms delay, eight steps per second and lack of camera
drift. Repeat with a rebound direction and check the tooltip after changing
the player preferences. Check Left Ctrl on a single copied lift both before
and after fixing its preview.

## Further gameplay checks

The [placement specification](../dev/in-progress/blueprint-placement.md)
includes manual scenarios. Priorities for a hands-on pass are physical
mouse presses and toolbar hit targets, camera panning during a held nudge,
cycling all three counts, actual Shift overrides, persistence across two
saves, fixed-height versus multi-stage lifts, and frame times over a
large running factory with ghosts appearing and disappearing.
