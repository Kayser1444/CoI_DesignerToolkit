# Transport Pillar Tools

- **Remove redundant pillars** (`Alt+Shift+P` by default). Drag over an area and release to remove unneeded belt and pipe pillars. The tool checks taller open columns first, where removing a pillar can make room for a building or vehicles. It rechecks support after each removal, so a highlighted pillar may stay if a previous removal made it necessary.
- **Force remove pillar** (`Ctrl+Alt+P` by default, Sandbox only). Click a highlighted transport pillar to remove it. A transport that loses required support can collapse.

Both tools are in the toolbar. You can change their shortcuts in BDT settings. Press `Esc` or right-click to leave the tool.

When you capture or update a blueprint from the world, BDT removes redundant transport pillar hints from the saved selection and keeps the hints needed by the captured routes. The game rebuilds supports for elevated buildings from their footprints, so BDT drops the buildings’ saved world-space pillar coordinates. The source build stays in place. The game can add supports when the destination terrain requires them.
