# Energy sources

## Agreed design

Measure gross electrical output. Keep consumption in vanilla consumption statistics. For every generator type and period the sum of all origins, including Unknown, must equal vanilla generation over those ticks. Count only accepted flows. Never infer supply from connectivity or rated capacity.

Steam carries category and source through pressure changes, industrial transformations and cascades. New steam gets its origin from the producing process. Track fuel at the boiler, stopping before fuel production. Mix proportionally at actual junctions and inside each buffer, respecting direction and priorities. Withdrawals preserve proportions until empty. Existing contents start Unknown at each load. Only aggregate electricity statistics persist. No tracked entities, buffer contents or blueprint dependencies are serialized.

Credit only the turbine extracting each increment of mechanical energy. Preserve joint (turbine type, category, source) shares in the shaft including flywheel reserves. Apply the same shares to each generator's actual electrical output. Keep entity-level tracking available for later inspectors.

| Category | Detail |
| --- | --- |
| Solar | Panel type |
| Nuclear | Reactor type |
| Combustion | Fuel |
| Energy recovery | Process building, including waste incineration, arc furnaces and scrubbers |
| Wind, geothermal, hydropower | Equipment type |
| Other | Identified but unclassified producer |
| Unknown | Unresolved origin |

Use explicit vanilla mappings and automatic fuel and process recognition. The planned mod API supports shared stable category identifiers, custom top-level categories, localized labels, optional icons and colors, source grouping and explicit overrides. Hide empty groups. Reserve a way to pass through stored electricity composition. Discharge appears as equipment while retaining charging origins.

## Statistics interface

Add Energy sources beside Top producers and All. Also allow selecting a generator type from vanilla production without replacing history buttons. Default to energy source, with optional turbine grouping then origin drill-down. Show navigable ancestry. Current uses last tick by default. Average 7 and 30 days over actual elapsed ticks, indicating incomplete coverage separately from Unknown.

Use selection percentages, adding island share in tooltips for the same period. Keep ten individual slices including Unknown if present. Group overflow into drillable Remaining sources and keep the full list. Other and Unknown retain distinct meanings.

### Save snapshots

The vanilla per-save string setting `bdtEnergySnapshot` holds average kW by generator, turbine, category and source separately for Current, 7 days and 30 days. Each period starts at its saved value. For a window of N ticks with t new observations, the displayed average is (saved average × (N − t) + sum of new samples) / N until t reaches N. Idle ticks count. Current switches at the first completed tick. An indicator identifies the live portion. Missing or invalid snapshots use the original elapsed-time warm-up.

This approximates the missing time series with uniform averages. Saving again captures the displayed blend and restarts replacement on the next load. Existing steam and flywheel reserves still start Unknown. No saved share is assigned to new generation.

The disposable UI fixture saved 8 MW in `26-12-26_13-42-04_4019.log`. Reloading in a separate process verified 8 MW in all three windows before simulation resumed in `26-12-26_13-43-08_3430.log`. EnergyContracts checks different pre-save distributions, replacement, re-saving and expiry.

### Statistics in BDT 0.20.0

Open Statistics → Electricity → Production → Energy sources for island totals. In Top producers or All, choose Sources beside a producer's history button to limit the same breakdown to that type. Mechanical generators also offer Turbine type. Select a row or chart segment to drill down. Click a breadcrumb to return directly to its level. Legend rows use vanilla product and building icons where available. Product segments use the game color, with charcoal and tan for coal and woodchips. Back retraces the selections and restores the production view. Hover to compare the selection and island shares.

Run `bdt_energy_ui` only in a disposable paused BDT Baseline with the regression build. It injects a known tick into tracking history and binds a test producer row through vanilla Values. The visible run in `26-12-26_11-52-39_1841.log` verified 8 MW island-wide, 6 MW for the generator, two turbine groups, partial 7-day coverage, 4 MW for low pressure and cleanup on switching to Consumption. The fixture does not exercise a populated live production list.

## Pilot sequence

1. Debug instrumentation and real-save validation. Check accepted steam, shaft contributions, nonzero output, discrepancies against vanilla, warm-up and simulation overhead. A matching total alone cannot validate origin.
2. Statistics UI after flow validation.
3. Public integrations and classification overrides.

Defer historical time series, electricity storage implementation, inspectors and standalone steam statistics. This document describes the target. See the pilot record below for implemented coverage.

## Pilot record

The Debug build installs passive Harmony hooks via `BDT.EnergyPilot.cs`. Release builds exclude the pilot. Inspect `[BDT.EnergyPilot]` in the game log. Each report gives completed ticks, cumulative accepted steam transfers, maximum absolute discrepancy in kW and the last seven days of average kW (partial during warm-up). Keys are generator / turbine / category / detail. An empty turbine field means direct output or unresolved shaft ancestry.

- Observe the quantity offered minus the unsent remainder from IoPortData. Resolve the sender from the receiving port. Seed existing product holdings as Unknown on first use and subtract the first incoming delivery from that seed.
- Observe recipe transformations for steam inputs and outputs. Resolve boiler fuels from the actual batch. Recognize nuclear reactor output by building type. Thermal storage tracks heat on charge and allocates its composition when water is accepted for discharge.
- On turbine simulation updates, keep input steam, exhaust and pending mechanical output separate. Mix accepted mechanical production into the shaft with the previous remaining balance. Actual generator output is the weight for electrical attribution.
- Sample the vanilla production rows at the end of ElectricityManager.updateStart. Compare shaft-driven outputs per type and all producers combined. Direct production uses vanilla rows, so this check primarily tests shaft accounting. It cannot certify individual origins.
- EnergyHistory holds one staging tick plus 600 completed ticks. Use Average(1), Average(Week) or Average(Month) on the simulation thread. The statistics panel samples during UI synchronization and keeps an independent snapshot for navigation.

### Reproduce

Run `dotnet run --project tools/EnergyContracts` for deterministic mixing, missing stock, turbine ancestry, inertia, warm-up, idle tick and window rollover checks. Build `dotnet build DesignerToolkit.sln -c Debug`. Use the workspace game controller with a dedicated session directory and an established BDT-enabled save. Unpause and check the log over at least 600 ticks. Compare performance samples at the same game speed. Stop only that test session.

The Jemsterr save dated 2026-12-23 14-12-57 began at step 2582665, speed 2. Baseline samples gave 20.03 ticks/s and 5.20 ms mean simulation update. First pilot samples gave 19.98–20.02 ticks/s and 5.23–5.49 ms. Short samples at different simulation steps and concurrent workspace activity limit performance conclusions.

At tick 1680 the first run recorded 8760 transfers and no per-type discrepancy. The seven-day shaft-driven average was 24 MW. Coal accounted for 15.448 MW via high-pressure turbines and 7.480 MW via low-pressure turbines. Unknown accounted for 1.072 MW. This run exposed a missing diesel mapping, subsequently corrected.

The repeat Debug run on the same save reached 600 ticks with 3188 accepted transfers. Both maximum per-type mechanical error and maximum island error were 0.0000 kW at reported precision. The seven-day breakdown reproduced 3302.58 kW of high-pressure coal and 563.61 kW of low-pressure coal. Diesel backup now appeared as Combustion / Product_Diesel (111.01 kW). A separate game instance started concurrently, so repeat timing was excluded. The test used the Jemsterr log identified by its save name and starting step.

### Coverage limits

The pilot uses one steam pool per entity and product. Separate internal paths for the same product, external inventory edits, pipe rebuilds, purges and shaft splits or merges need dedicated tests. Only observed transfers are tracked. Unsupported paths can leave Unknown or stale proportions. Reactor output currently inherits reactor identity at the outlet. Classification covers a subset of vanilla processes. Mixed-fuel custom recipes, integrations, selectable in-game views and persistence are outside this first engine test.

### Controlled common steam network

The opt-in regression command `bdt_energy_test` in [EnergyChecks.cs](../../../tools/Regression/EnergyChecks.cs) passed on the disposable paused BDT reference game. The fixture creates seven pipes, three source buildings, two high-pressure turbines on separate shafts, a pipe connector, a low-pressure turbine with a flywheel and generator, and a depleted steam sink. Each upstream shaft has its own generator to let the turbine process repeated batches. Only the LP generator receives scripted electrical demand.

```text
Reactor       -> HP turbine -> 3 LP ─┐
Coal boiler   -> HP turbine -> 3 LP ─┼─ connector -> LP turbine -> flywheel -> generator
Exhaust scrubber -----------> 1 LP ─┘
```

Source batches are scripted at real output ports. Boiler and scrubber attribution uses vanilla recipe inputs and outputs. No fuel supply or reactor operation is simulated. The fixture steps actual pipes, turbines and connector in a controlled order. Each HP turbine consumes four units and sends three in its first delivery. One unit remains upstream on each branch. The independent reference is the change in vanilla connector stock after each branch arrives, before any withdrawal.

| Measurement | Nuclear | Coal | Exhaust scrubber | Total |
| --- | ---: | ---: | ---: | ---: |
| Accepted LP steam | 3 | 3 | 1 | 7 |
| First withdrawal | 1.285714 | 1.285714 | 0.428571 | 3 |
| Retained before and after blocked retry | 1.714286 | 1.714286 | 0.571429 | 4 |
| Full LP turbine batch | 1.714286 | 1.714286 | 0.571429 | 4 |
| Pending LP mechanical share | 42.857143% | 42.857143% | 14.285714% | 100% |

Checks require exactly the three named origins and absolute error below 1e-8 on unrounded quantities or fractions. A first run detected a spurious Unknown contribution of 6.66e-11 mechanical units. EnergyMix now credits the physical quantity independently of fractional rounding. The repeat passed with no Unknown. The offline contracts also cover unequal 3:2:1 quantities, all arrival permutations, recovery-only refill and the four-unit rounding regression.

To reproduce, build Debug with `-p:BdtRegression=true`. Use the temporary deployment pattern in `tools/test-release.ps1`, start only the paused sandbox `BDT reference game/Baseline`, then send `bdt_energy_test` via GameConsoleCmd. Look for `PASS energy` and `COMPLETE`. Stop without saving and restore the normal DLL. This test is separate from the release suite.

### Electrical output and flywheel discharge

The extended fixture passed in `26-12-26_11-14-47_0002.log`. Eight fills of seven units each supplied fourteen four-unit LP batches. Every refill checked actual connector arrivals of 3 nuclear, 3 coal and 1 recovered unit. The shaft started empty. The fixture steps vanilla shaft and turbine updates and requests 500 kW from the connected generator during charging, then maximum output during discharge. This is a controlled component test in a paused world. The island grid does not determine dispatch.

| Generator phase | Producing ticks | Sum of kW readings | Nuclear | Coal | Recovery |
| --- | ---: | ---: | ---: | ---: | ---: |
| LP turbine running | 834 | 417,000 | 42.857143% | 42.857143% | 14.285714% |
| All turbines idle | 956 | 1,332,360 | 42.857143% | 42.857143% | 14.285714% |

Each producing tick had exactly three origins with LP ancestry, and their sum matched the returned generator output within 1e-8 kW. Maximum absolute share error was 2.70e-15 or less. During discharge the LP turbine reported no input and zero mechanical production. Both HP turbines were idle on isolated shafts. The shaft reserve fell from 2,725,672 to 518,477 internal units, matching the measured withdrawal of 2,207,195. Capacity excluding the flywheel was 192,000. Output stopped at the vanilla cutoff with some energy still stored. The fixture also exposed a missing history slot on an idle first tick. The offline startup check covers the fix.

### Changing sources while the generator draws power

Run `bdt_energy_blend` on a fresh instance of the same paused fixture. Keep `bdt_energy_test` as the fixed-supply control. In the blend test the two HP turbines run out of input after the original eight fills. The LP turbine finishes its mixed batch, leaving 2,725,672 of 5,192,000 shaft units stored. With the common line empty, the scrubber alone supplies four more LP batches under the same 500 kW electrical demand.

The expected fraction of energy from the original supply starts at one. For each deposit multiply that fraction by the reserve measured immediately before the deposit divided by the reserve immediately after it. Use vanilla shaft readings and check their difference against actual turbine output. Proportional generator withdrawals leave the fraction unchanged. The retained share carries the original 3:3:1 mix and every new unit is recovered energy. Check the returned electrical output and each source fraction on every producing tick.

The connected test passed in `26-12-26_11-33-29_7194.log`. The fixed-supply control repeated its original 956-tick discharge and unchanged mix in `26-12-26_11-34-10_8068.log`. Values during charging are the last generating tick of each batch.

| Stage | Original energy remaining as share of reserve | Nuclear | Coal | Recovery |
| --- | ---: | ---: | ---: | ---: |
| Switch | 100% | 42.857143% | 42.857143% | 14.285714% |
| Batch 1 | 89.877237% | 38.518816% | 38.518816% | 22.962369% |
| Batch 2 | 81.275212% | 34.832234% | 34.832234% | 30.335533% |
| Batch 3 | 73.898677% | 31.670861% | 31.670861% | 36.658277% |
| Batch 4 | 67.521394% | 28.937740% | 28.937740% | 42.124520% |
| Discharge | 67.521394% | 28.937740% | 28.937740% | 42.124520% |

The switch covered 400 generating ticks. With all turbines idle, the final proportions held for another 1,184 generating ticks until cutoff. Storage fell from 3,409,672 to 518,477 units, equal to the generator's measured withdrawal of 2,891,195 units. Maximum absolute share error across the run was below 1.4e-14. The offline contracts separately exercise two source switches and a complete drain.

Outstanding cases include priority routing, thermal storage, solar and longer paired performance runs.
