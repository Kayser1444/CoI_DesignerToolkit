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

## Storage-style indicator

The revised strip uses a single reservation span. Offline tests cover a full
delivery of 50 units, mixed materials with 30 on site and 40 incoming out of
102, a canceled delivery, no materials and pickups from a partially cleared
site. The earlier live checks predate the change to the strip's appearance.

## Settings regression checks

The original settings definitions rejected a pollution reset to 360 because
the allowed range was 0–0. The offline Update43Contracts runner now validates
every integer setting's reset target and all three averaging ranges. With
an in-memory preference store it exercises both averaging tabs, zero, a
one-day increment, a custom 45-day default, and resets back to factory values.
It also checks that changing and resetting the indicator affects only the
Player preferences tab's reset availability.

## Remaining visual checks

- On each tab, toggle a checkbox and reset a dropdown. Verify that controls
  and subsequent rows stay still as arrows appear in the right margin.
- Set pollution and radiation to zero, step up and enter a value directly.
  Verify that each reset arrow restores the value shown on hover.
- Check that Restore defaults disables after the last change is reset. On
  World settings, open and cancel reset confirmation. Verify that the compact
  save button stays on the same row at the right edge and remains available
  when Restore defaults is disabled. Check a long translation such as German.

- Compare the strip with storage at several UI scales. Check the inset,
  position and opacity. Hover an empty area of the strip on a mixed-material
  upgrade and check each product's delivered, incoming and pending counts.
- Follow a grouped belt or rail selection through assignment, cancellation,
  delivery and completion. Verify that the line disappears on full delivery.
- Dismantle a structure and watch the pickup segments shrink. Check the
  tooltip while a pickup is assigned.
- Change a personal preference and an overlay state, then switch worlds and
  return. Check the three reset actions and vanilla new-game overrides.
