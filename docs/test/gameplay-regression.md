# BDT gameplay regression

Run from the installed DesignerToolkit checkout with PowerShell 7.2 or newer and the .NET 8 SDK. Close Captain of Industry first. Steam must be signed in. The full run uses the sibling CoI_KaysersWorkspace launcher and the Baseline save in the current player's Saves folder. On the reference machine, a full run takes about 45 seconds.

```powershell
pwsh -NoProfile -File ./tools/test-release.ps1
```

The default VS Code test task runs the same command. Use `-Offline` to skip installing DLLs and starting the game. Use `-Language sv-SE` for a Swedish live run. English is the default. For another Steam installation, point `CAPTAIN_INDUSTRY_MANAGED_PATH` at its Captain of Industry_Data/Managed directory.

## Release checks

Before the preparation commit, use the full run above once for the finalized candidate. If the suite already passed, confirm the existing report with the following read-only check.

```powershell
pwsh -NoProfile -File ./tools/test-release.ps1 -Verify
```

Report offline and live results separately. Investigate any FAIL, REVIEW, missing or incomplete result before packaging or publishing. Document intentional expectation changes and rerun the full suite after corrections. A new full attempt replaces the prior result immediately. Offline runs have a separate report and cannot qualify a release.

The check covers BDT and linked AutoHelpers sources, package files, build and regression tools, the game libraries and the Baseline used by the full run. The preparation commit and private `changelog.md` status changes preserve the pass. Use the same game libraries throughout.

Follow `coi-release-flow` for the preparation commit, push and packaging order. Release packaging verifies the candidate before building and again before replacing any ZIP. The suite also checks the archive contents in memory. To check packaging alone without deploying or writing a release ZIP, use `pwsh -NoProfile -File ./build.ps1 -Configuration Release -CheckPackage`.

After packaging and before handoff or upload, verify the actual ZIP. Substitute its path below. The command checks the candidate and compares the filename and SHA-256 with the private record in `artifacts/regression/package.json`. It never starts the game. If the archive is missing or different, stop and locate the verified file or repackage the unchanged candidate.

```powershell
pwsh -NoProfile -File ./tools/test-release.ps1 -Verify -ZipPath "<actual ZIP path>"
```

## Baseline

Keep **BDT reference game / Baseline** unchanged. The small Sandbox map has all research, no test installations and the simulation paused at tick 2. The runner checks the file hash before and after the run. It verifies the loaded world ID, tick, pause state, language, mod version and assembly identity. The managed game closes without saving. No setup within the world is needed.

The opt-in Debug build goes under `bin/Regression`. It includes [the live checks](../../tools/Regression/RegressionFixture.cs) only when built with `BdtRegression=true`. The runner backs up the installed mod and Harmony DLLs before deploying, stops its own session on success or failure, then restores and verifies the files. Keep other builds and game sessions closed during the full run. If a manual interruption prevents cleanup, close the test process and recover the original DLLs from the run directory before trying again.

## Results

- Read `artifacts/regression/latest.json` for the latest full attempt or `latest-offline.json` in the same directory for the offline attempt. The `run` field identifies the detailed report, build output and backups. These files and the saved game stay private.
- A complete pass exits with code zero. A missing group, assertion error, timeout, unexpected game save, game error, BDT warning or failed restoration fails the run. Check the first failing stage and the referenced game log. A running or interrupted report is incomplete.
- The runner checks a ZIP in memory. It leaves existing release files untouched.

## Coverage

The offline stage builds both configurations, checks for leaked test classes in Release, validates the configuration and nine translation files, runs the update and undo checks against both mod assemblies and exercises groundwater discovery and history. The nine [energy checks](../../tools/EnergyContracts) cover proportional mixing, turbine and flywheel ancestry, snapshots, drill-downs and chart geometry. There are 41 offline checks, of which 31 also run against Release, for 72 results. The [offline cases](../../tools/Update43Contracts) include mixed cargo, product removal, research downgrades, transport cleanup, cut recovery, construction reservations, pillar hints, radiation shielding, key bindings and preferences.

The 19 live groups share one launch and keep the clock paused throughout. The suite stops at the first failure because later cases reuse earlier installations.

| Cases | What they verify |
|---|---|
| Library and blueprints | In-memory books, native import and export, dimensions, worker requirements, controls, nested moves, folder fallback, Markdown, metadata and order on update, recycling and permanent deletion inside the bin |
| Normalization and research | Physical balancer priorities across all eight orientations with normalization on and off, dependent research suppression and restoration |
| Installation and placement | Real construction orders for three stores, a flat belt and four pipe tiers, conversion from ghosts using BDT Instant build, single and grouped matching, nudge modifiers, rotation, history, conflict counts, repeated placement, transport endpoints and fixed-height lifts |
| Ruler and layout | Tile measurements, both number modes, localized hints, crossing rulers, hover selection, resizing, moving, canceling, parking, individual and bulk removal, generated box geometry |
| Transports and rendering | Tier selection, throughput and limits, elevated pipe and support visibility, both sets of pipe textures in preview, construction and finished materials across all three preferences, zoom clipping and legacy routing rules |
| Environment | Controlled daily samples for pollution and radiation history, averaging and resets |
| Pillars | Protect required supports, add a spare pillar to an elevated pipe, remove it with each tool and verify the original supports remain |
| Undo and cut | One-step removal of the generated batch, then cutting a completed store, moving it and restoring it |
| Fluid, replace and cleanup | Connected water source, empty pipe and sink, source coloring, inserting and undoing a balancer, removal and restoration of a disconnected belt alongside the connected line |

## Boundaries

The checks feed controller inputs directly and inspect state, UI geometry and materials. Review physical mouse picking, keyboard timing, camera feel, visual quality and frame rate during play. The fast run uses controlled samples for throughput and environmental calculations. Actual production over time, truck routes, save/reload behavior and cross-world persistence need separate scenarios. The test books have disk serialization disabled. The pillar checks use expendable supports. Forcing removal of an essential support can leave a floating transport and trigger a native error.
