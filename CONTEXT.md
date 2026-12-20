# Blueprint Designer's Toolkit

BDT extends Captain of Industry's blueprint-design and area-editing workflows while preserving vanilla-compatible saves and interactions.

## Language

**Removal control**:
The vanilla-style inspector interaction that toggles a regular removal order and exposes quick removal with its live Unity cost in an interactive floater.
_Avoid_: Trash button, quick-remove button

**Removal scope**:
The per-product quantities captured by a one-shot regular removal order. Missing quantities are considered fulfilled; future products never enlarge the scope.
_Avoid_: Target contents, removal quota

**Product**:
Any material transported or buffered by an entity, including raw materials such as ore. This deliberately follows vanilla terminology.
_Avoid_: Goods, raw materials (as the general category)

### Blueprint placement

**Nudge mode**:
A placement mode in which the player can position a blueprint provisionally, adjust it by whole tiles and then confirm placement.

**Provisional placement**:
A blueprint preview fixed at a world position for inspection and adjustment. It creates no construction orders or ghosts.
_Avoid_: Ghost, placed blueprint

**Snap-to-present**:
An optional alignment aid that matches a held blueprint to nearby built structures and construction ghosts for upgrades or extensions. It can be used with or without nudge mode.

**Placement conflict**:
A previewed item that the game's placement checks flag as invalid at its current position. A weak alignment match alone does not count as a conflict.

**Placement summary**:
Three counts that let the player inspect a provisional placement. They group entities by whether they would be skipped, require explicit confirmation, or match or connect to existing structures without needing confirmation.
