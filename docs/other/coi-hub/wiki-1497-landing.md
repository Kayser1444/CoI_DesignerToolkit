![Kayser’s Blueprint Designer’s Toolkit](/content-images/9f94f3682d74f1062bcf4b5af4afec0e8bb04233283e12ab8f123f29f80d7f4e/bdt-00.jpg)

Use **Blueprint Designer’s Toolkit (BDT)** to fit a design into an existing factory, test it and share it. The player who imports your blueprint can use it without BDT.

## Fit an extension to a factory

Try this with a blueprint that has a belt or pipe you can join to an existing line. You can do the whole check without placing a building.

1. Press **Alt+L** and drag the ruler across the available space. Press **Esc** to leave the guide in view. In **Blueprints → Library**, select your design and compare its footprint and height with the space you measured.
2. Click **Place**. Hold the preview near the connection and press **J** to switch on snapping. Hover over the magnet to see how many parts line up.
3. Press **K** and click once to hold the preview. Move the camera around it. Click a red count to visit each obstruction. Use the arrow keys to shift the plan one tile at a time.
4. Check the join. A green match can coexist with a red obstruction elsewhere. Red items will be skipped. Yellow items need **Shift** to approve a replacement. Click again to place, or right-click to go back to ordinary placement.

![A factory upgrade aligned with 230 matches and zero conflicts](/content-images/0f840116c9730b6908c5c3f4f7bde1b995667c2f8b3197a86a00a718405d2f16/nudge-fit.jpg)

*The finished fit shows 230 matches and zero conflicts. For the steps shown in this example, see {{link:1529}} and {{link:1516}}.*

### Why does a five-tile measurement need more room?

Measure three tiles along X and four along Y. The diagonal is **5 tiles** between centers. The rectangle covers **4 × 5 tiles** because it includes both endpoints. Compare the rectangle in {{link:1527}} with the saved footprint in {{link:1511}}. Press **Alt+B** to check overhead clearance and vehicle aprons with {{link:1509}}.

## Connect the new block

Trace a pipe with {{link:1504}} and {{link:1518}}. If the route climbs too early, try {{link:1507}}. To reuse an old test rig, empty the lines with {{link:1521}} before you clear disconnected pieces with {{link:1501}}.

## Check the line under load

Select a belt and turn on its throughput display. Press **Alt+T** to show the readings. To compare several lines, press **Shift+Alt+T**, drag over the block and give them the same averaging period. A line moving 45 items/min with room for 60 is at **75%**. Switch between rates and percentages to distinguish a busy belt from a fast one.

![Pipe III displaying a 30-day average with a Sandbox limit of 250 items per minute](/content-images/3c7fcc5e2f8be169983fe84593837a486122ed57a56934c5656c8a9935371243/bdt-19.jpg)

*This pipe has **Display throughput** enabled. The 30 is the averaging period in days. The 250 is its Sandbox rate limit in items per minute. See {{link:1531}}. In Sandbox, try a lower input rate with {{link:1532}}.*

## Test an earlier stage in Sandbox

Open the research tree and right-click a completed technology. Check the blueprint book for substitutions and skipped machines. Place the design and inspect the recipes that survived. Choose **Restore all** before testing the full design again. The test leaves your saved blueprint intact.

See {{link:1525}}, {{link:1508}} and {{link:1519}}.

## Save the fix and share it

Select the original blueprint and choose **Update**. Capture the corrected area, then check its description and folder. With the recycle bin enabled, you can recover the previous version. Use **Copy as Markdown** for a parts and costs table to go with the blueprint you share.

![The Update control on an existing blueprint in the Library](/content-images/8058b1b17b025a226bfa928b74adf2e10366be99582ab75ea1c46055e80fef82/bdt-01.jpg)

*Update replaces the design in its existing slot. See {{link:1534}}, {{link:1524}} and {{link:1512}}.*

## Check the impact on the island

Use **Alt+P** to compare emissions before and after the expansion. If the new block draws groundwater, check the pump’s estimated sustainable draw. For a nuclear production line, press **Alt+R** to locate unsafe inventory.

See {{link:1520}}, {{link:1526}} and {{link:1523}}.

## Find a tool or change its defaults

Open **Mod Settings** with **Alt+M**. Use **Player preferences** for choices such as Nudge distances and **World settings** for this save. To change shortcuts, open **Settings → Controls**.

For sync and reset behavior, see {{link:1528}}. Browse all {{link:1498}}, the {{link:1499}} table and {{link:1500}}.

## Manual installation

Extract the BDT folder into `%AppData%\Captain of Industry\Mods` and enable the mod when starting or loading a game.
