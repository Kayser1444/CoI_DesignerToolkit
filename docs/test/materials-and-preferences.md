# Materials and preferences checks

On 15 December 2026 the AH PreferenceContracts runner checked typed imports,
source priority, separate namespaces, reset markers, validation and new-world
precedence. BDT's Update43Contracts runner checked mixed products, per-section
clamping, shared truck identities, cancellations and direct buffer lookup
against game assemblies. Both Debug builds passed.

## Live checks

A temporary instrumented Debug build used a separate PlayerPrefs prefix and
removed the test keys. It built the three tab contents, wrote and reread the
indicator toggle, changed a new-world default and checked that the active
world value remained unchanged. It instantiated the native construction UI
and checked that the extra row was at index 2 below the bar.

The ATD test 2 fixture from 6 December at 12-51-35 had one active site. The
instrumentation ran the view refresh and tooltip builder against that site.
It produced one visible segment with one assigned truck, including when
wrapped in the game's grouped progress object. The managed test process
closed normally. The temporary instrumentation was removed before the final
build. Direct buffer lookup was added after the live check and tested offline.

## Remaining visual checks

- Inspect a mixed-material upgrade at several UI scales and hover a small
  segment. Verify the colors and alignment against the product icons.
- Follow a grouped belt or rail selection through assignment, cancellation,
  delivery and completion. Verify that the line disappears on full delivery.
- Dismantle a structure and watch the pickup segments shrink. Check the
  tooltip while a pickup is assigned.
- Change a personal preference and an overlay state, then switch worlds and
  return. Check the three reset actions and vanilla new-game overrides.
