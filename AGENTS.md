# DesignerToolkit instructions

Read the [shared workspace instructions](../AGENTS.md) and
[BDT-specific guidance](.github/instructions/DesignerToolkit%20mod%20instructions.instructions.md).

## BDT release preparation

Follow `coi-release-flow`. Require one passing [full gameplay regression suite](docs/test/gameplay-regression.md)
per candidate before the preparation commit. Reuse an existing pass when
`pwsh -NoProfile -File ./tools/test-release.ps1 -Verify` succeeds. Otherwise
run `pwsh -NoProfile -File ./tools/test-release.ps1`. Report offline and
live checks separately. Investigate every FAIL or REVIEW and document
intentional changes to expectations. Rerun after corrections. Hold packaging
and publication until the full suite passes.

After packaging and before handoff or upload, run
`pwsh -NoProfile -File ./tools/test-release.ps1 -Verify -ZipPath "<actual ZIP path>"`
to confirm the candidate and exact archive without another game session.
