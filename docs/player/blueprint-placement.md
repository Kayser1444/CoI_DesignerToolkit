# Line up and fine-tune a blueprint

For an upgrade, take the next stage of your factory from the Library and
press **J**. Move it near the first stage. A thin line joins the magnet’s
tips when the preview snaps, even if it was already in the right place.

The turquoise fill shows how many buildings and transports in the preview
line up with or connect to existing structures. One connection on a large
extension gives a small sliver. If half the items match, the magnet fills
halfway. The tooltip shows the exact count. Each item counts once, even
with several connections. A full magnet can still leave something in the way.

Press **K** and click once to hold the preview still. You can now pan
around the factory and inspect it without moving the blueprint. This
first click issues no orders.

| Control while the preview is fixed | Action |
|---|---|
| Arrow keys | Move one tile in the nearest screen direction. |
| Shift + arrow | Move 4 tiles by default, the width of one terrain designation. |
| Ctrl + arrow | Move 16 tiles by default. Ctrl takes priority over Shift. |
| Q / E | Lower or raise the preview. Shift changes five levels where supported. |
| Rotate or flip | Turn the preview around the current anchor. |
| Left click in the world | Confirm at the locked position. |
| Shift + left click | Allow the game's overrides and keep nudge mode for another copy. |
| K, right click or Esc | Release the preview and return to normal placement. |

Hold a direction to repeat. Change or release the modifier to adjust
the distance on the next step. Each step starts at the current position,
so an off-grid preview keeps its offset when you move it by 4 or 16 tiles.
Release Shift before clicking to place a single copy without overrides.

### Inspect before confirming

Click a count to centre the camera on each affected entity in turn.
You can switch colours and pick up where you left off.

- **Red** items will be skipped even with Shift.
- **Yellow** items need Shift, including replacements that need permission.
- **Green** items match or connect to existing structures without needing
  confirmation. A building counts once even if several ports connect.

Ordinary new construction on empty ground adds no count. After moving
the preview, let the checks finish. If you see **Checking placement…**,
review the refreshed counts and click again. If the entire preview is
off screen, the first click brings it back into view.

### Use snapping independently

Snap-to-present works for blueprints and clipboard entries, including
single buildings, cut items and copies recalled from history. It can
line up an extension with an exposed transport port or match built
structures and construction ghosts. It preserves orientation. Adjust
elevation manually to keep horizontal snapping only for this copy.
Toggle J off and back on to restore vertical snapping.

While the preview is fixed, J changes the setting for the next free
preview. Switching clipboard entries releases the preview and keeps
nudge mode on. For drag placement, leave nudge mode with K. Only the
first copy snaps.

Nudge mode also works for ordinary single-stage building placement from
the construction menu. Use the game's usual controls when setting a
lift's base and height separately. A lift copied at a fixed height or
included in a blueprint moves with the preview. For a single copied lift,
hold Left Ctrl **before** fixing the preview to choose a new height.
After you fix it, Ctrl moves the lift at its copied height.

### Settings

J updates **World settings** for this save. Snap-to-present starts off.
Use **New world defaults** to change the starting preference for future
worlds. Nudge mode starts off each time you open a placement tool.
You can rebind J, K and all four directions separately in the game's
keybinding settings. To change either distance, open BDT’s **Player
preferences** under **Build behaviors**. Enter a value from 1 to 64 tiles
for each modifier. The nudge tooltip shows your current distances.
