#if DEBUG
// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using CoI.AutoHelpers.Logging;
using Mafi;
using Mafi.Collections;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Console;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Blueprints;
using Mafi.Core.Entities.Static;
using Mafi.Core.Factory.Lifts;
using Mafi.Core.GameLoop;
using Mafi.Core.Prototypes;
using Mafi.Core.Factory.Transports;
using Mafi.Unity.InputControl.Factory;
using Mafi.Core.UiState;
using Mafi.Unity.InputControl;
using Mafi.Unity.Ui.Controllers.LayoutEntityPlacing;
using Mafi.Unity.UiStatic;
using UnityEngine;

namespace CoIDesignerToolkit;

internal sealed partial class PlacementSession
{
    /// <summary>Exercises the installed preview, validation and toolbar without scheduling a placement.</summary>
    internal sealed class Fixture
    {
        private readonly DependencyResolver resolver;
        private readonly ModLogger log = new("BDT.Placement");
        private bool running;
        internal Fixture(DependencyResolver resolver) => this.resolver = resolver;

        [ConsoleCommand(true, true, "Verify a clipboard preview in a paused world without building.", "bdt_placement_fixture")]
        private void Run()
        {
            if (running) return;
            running = true;
            var events = resolver.Resolve<IGameLoopEvents>();
            var checks = Exercise();
            int next = 0;
            events.SyncUpdate.AddNonSaveable(this, Advance);

            void Advance(GameTime time)
            {
                if (Time.frameCount < next) return;
                try
                {
                    Require(time.IsGamePaused, "Pause the game before testing.");
                    if (checks.MoveNext()) { next = Time.frameCount + checks.Current; return; }
                    log.Info("Placement fixture OK");
                }
                catch (Exception ex) { log.Exception(ex, "Placement fixture FAIL"); }
                finally
                {
                    if (next <= Time.frameCount)
                    {
                        events.SyncUpdate.RemoveNonSaveable(this, Advance);
                        checks.Dispose();
                        running = false;
                    }
                }
            }
        }

        private static void Require(bool ok, string error)
        {
            if (!ok) throw new InvalidOperationException(error);
        }

        internal IEnumerator<int> Exercise(Tile3i? testOrigin = null)
        {
            Require(s_active == null, "Another placement tool is active.");
            var history = resolver.Resolve<EntityMassPlacerHistoryController>();
            var placer = history.m_entityPlacer.Instance;
            var original = DesignerToolkitSettings.SnapToPresent;
            var context = resolver.Resolve<BlueprintsLibrary>().m_serializationContext;
            var target = resolver.Resolve<EntitiesManager>().GetAllEntitiesOfType<ILayoutEntity>()
                .First(x => x.IsConstructed && x.Prototype is not LiftProto && x.Prototype.Ports.Length > 0
                    && (!testOrigin.HasValue || x.Transform.Position == testOrigin.Value)
                    && !x.Prototype.IsUnique && x.Transform.Position.X > 10 && x.Transform.Position.Y > 10);
            var empty = ImmutableArray<TileSurfaceCopyPasteData>.Empty;
            var data = new Lyst<EntityConfigData>
            {
                new EntityConfigData(target.Prototype, context) { Transform = target.Transform }
            };
            Require(!placer.IsActive, "Paste tool is already in use.");
            try
            {
                placer.Activate(this);
                placer.SetLayoutEntityToPlace(target.Prototype);
                var state = Sessions.GetValue(placer, _ => throw new InvalidOperationException("Activation hook missing."));
                void CheckDividers(string mode)
                {
                    var bar = placer.m_toolbox;
                    int previous = -1;
                    for (int i = 0; i < bar.m_toolboxItems.Count; i++)
                    {
                        if (!bar.m_toolboxItems[i].IsVisible())
                        {
                            Require(!bar.m_verticalDividers[i].IsVisible(), $"{mode}: stray divider at hidden slot {i}");
                            continue;
                        }
                        if (previous >= 0)
                            Require(bar.m_verticalDividers[previous].IsVisible(), $"{mode}: missing divider between {previous} and {i}");
                        previous = i;
                    }
                    Require(previous >= 0 && !bar.m_verticalDividers[previous].IsVisible(), $"{mode}: unexpected trailing divider");
                }
                Require(state.Eligible && !state.CanSnap && !state.enabled, "Construction menu controls");
                CheckDividers("Construction menu");
                Copy();
                Require(state.CanSnap && !state.enabled, "Single copied building");
                CheckDividers("Clipboard");
                if (!DesignerToolkitSettings.SnapToPresent) state.ToggleSnap();
                yield return 3;
                var origin = target.Transform.Position;
                var probe = origin;
                state.Align(ref probe);
                Require(probe == origin && state.heldMatch == origin, "Exact match");
                state.RefreshSnap();
                Require(state.snapAppearance == 2 && state.magnetFill == 13 && state.shownMatches == 1
                    && state.shownTotal == 1, "Full magnet on an exact match");

                // Start a real snapshot six tiles away, then follow the same anchor across its edge.
                var pose = placer.m_helper.Transform;
                if (placer.m_helper.SetPosition(origin.AddX(-Padding))) placer.ApplyTransform(pose);
                state.InvalidateLayout();
                state.ReadSurroundings();
                var edge = placer.m_helper.Transform;
                if (placer.m_helper.SetPosition(origin)) placer.ApplyTransform(edge);
                probe = origin;
                state.Align(ref probe);
                Require(state.heldMatch == origin, "Exact match at snapshot edge");
                probe = origin.AddX(1);
                state.Align(ref probe);
                state.RefreshSnap();
                Require(probe == origin && state.magnetFill == 13, "Match dropped at snapshot edge");
                state.ReadSurroundings();
                Require(state.snapshot.Position == origin, "Held match prevented snapshot refresh");
                state.revision = s_revision + 1; // Simulate an invalidation between sync and input.
                probe = origin.AddX(1);
                state.Align(ref probe);
                Require(probe == origin && state.heldMatch == origin, "Match dropped while awaiting sync");
                state.ReadSurroundings();
                bool Press(KeyBindings keys, KbModifiers extra = KbModifiers.None, bool held = false)
                {
                    var binding = keys.Primary.IsEmpty ? keys.Secondary : keys.Primary;
                    Require(!binding.IsEmpty, "Unbound placement test control");
                    var input = placer.m_shortcutsManager;
                    var down = input.m_keyDown;
                    var up = input.m_keyUp;
                    var modifiers = input.m_modifiersOn;
                    var previousKeys = input.m_keysOn;
                    try
                    {
                        input.m_keysOn = default;
                        input.m_keysOn.Add(binding.Key);
                        input.m_keyDown = held ? KeyCode.None : binding.Key;
                        input.m_keyUp = KeyCode.None;
                        input.m_modifiersOn = binding.Modifiers | extra;
                        return placer.InputUpdate();
                    }
                    finally
                    {
                        input.m_keyDown = down;
                        input.m_keyUp = up;
                        input.m_modifiersOn = modifiers;
                        input.m_keysOn = previousKeys;
                    }
                }
                var drag = placer.m_dragPlacementHelper;
                drag.startDrag();
                state.RefreshSnap();
                Require(state.magnetFill == 0, "Drag retained magnet fill");
                Require(drag.IsDragging && !state.Searching && drag.m_dragStartTile == origin, "Drag origin");
                Require(placer.getCursorPosition(drag.getCursorHints()) == origin, "Initial pointer delta");
                drag.updateDragPreviews();
                Require(!drag.HasDragCopies, "Stationary pointer created extra copies");
                drag.cancelDrag();
                Require(state.Searching, "Release after drag");
                Require(Press(HotkeysRegistry.NudgeMode) && state.enabled, "Nudge binding");
                // Canceling the drag returns the live preview to the physical cursor.
                // Re-establish the intended test position before the provisional click.
                var beforePin = placer.m_helper.Transform;
                if (placer.m_helper.SetPosition(origin)) placer.ApplyTransform(beforePin);
                Require(placer.m_helper.Transform.Position == origin, "Initial nudge anchor");
                state.Pin();
                yield return 6;
                state.UpdateSummary();
                Require(state.counters[2].Items.Count == 1, "Expected one identity match");
                CheckDividers("Provisional placement");
                Require(!placer.m_dragPlacementHelper.canDrag(), "Drag enabled during nudge");
                Require(Press(HotkeysRegistry.NudgeRight), "Nudge right binding");
                var step = placer.m_helper.Transform.Position - origin;
                Require(Math.Abs(step.X) + Math.Abs(step.Y) == 1 && step.Z == 0, $"One tile at absolute height, from {origin} to {placer.m_helper.Transform.Position}");
                Require(Press(HotkeysRegistry.NudgeLeft) && placer.m_helper.Transform.Position == origin,
                    "Opposite nudge binding");

                int shift = DesignerToolkitSettings.NudgeShiftStep;
                int ctrl = DesignerToolkitSettings.NudgeCtrlStep;
                bool right = placer.m_terrainCursor.TerrainManager.IsValidCoord((origin + step * (shift + ctrl + 1)).Xy);
                var along = right ? HotkeysRegistry.NudgeRight : HotkeysRegistry.NudgeLeft;
                var back = right ? HotkeysRegistry.NudgeLeft : HotkeysRegistry.NudgeRight;
                var unit = step * (right ? 1 : -1);
                Require(Press(along, KbModifiers.LeftShift) && placer.getHeightAnchorPosition() == origin + unit * shift,
                    "Shift nudge");
                state.nextStep = 0;
                Require(Press(along, KbModifiers.RightCtrl | KbModifiers.LeftShift, held: true)
                    && placer.getHeightAnchorPosition() == origin + unit * (shift + ctrl), "Ctrl priority during repeat");
                state.nextStep = 0;
                Require(Press(along, held: true) && placer.getHeightAnchorPosition() == origin + unit * (shift + ctrl + 1),
                    "Release modifiers during repeat");
                Require(Press(back, KbModifiers.LeftCtrl) && Press(back, KbModifiers.RightShift) && Press(back)
                    && placer.getHeightAnchorPosition() == origin && !state.Searching && state.repeat == null,
                    "Modified nudges changed snap, height or confirmation");
                log.Info($"Nudge steps 1/{shift}/{ctrl}, held modifier changes and reverse movement passed.");
                state.Move(1, 0, 0);
                Require(placer.getHeightAnchorPosition() == origin.AddX(1), "Nudge lock");
                Require(Press(HotkeysRegistry.SnapToPresent) && !DesignerToolkitSettings.SnapToPresent,
                    "Snap binding while pinned");
                Require(placer.getHeightAnchorPosition() == origin.AddX(1), "Toggle moved a fixed preview");
                placer.rotate();
                Require(placer.m_helper.Transform.Position == origin.AddX(1), "Rotation anchor");
                state.ToggleSnap();
                Copy();
                Require(!state.locked && state.enabled && state.Searching && !state.summaryVisible, "History switch");
                CheckDividers("After clipboard switch");
                log.Info("Placement toolbar dividers passed with and without snap and summary controls.");
                state.Pin();
                state.ManualHeight();
                state.repeat = true;
                Require(RepeatAfterConfirmation(false, placer), "Released Shift lost the repeat");
                placer.reactivateForPlacingNextEntity();
                Require(state.enabled && !state.locked && !state.manualHeight && state.Searching,
                    "Repeat did not enter free nudge mode");
                log.Info("Drag origin, stationary pointer and repeat lifecycle passed.");
                var others = resolver.Resolve<EntitiesManager>().GetAllEntitiesOfType<ILayoutEntity>()
                    .Where(x => x.IsConstructed && x.Prototype is not LiftProto && !x.Prototype.IsUnique
                        && x.Id != target.Id && x.Transform.Position.Xy.DistanceSqrTo(origin.Xy) < 6400)
                    .Take(63).ToArray();
                Require(others.Length > 0, "Need a second building for the group check");
                foreach (var other in others)
                    data.Add(new EntityConfigData(other.Prototype, context) { Transform = other.Transform });
                Copy();
                // Multi-item paste follows the current cursor. Put the first item back over its source.
                var held = (LayoutEntityPreview)placer.m_entityPreviews.First.Key;
                var delta = origin - held.Transform.Position;
                var groupAnchor = placer.m_helper.Transform.Position + delta;
                var old = placer.m_helper.Transform;
                if (placer.m_helper.SetPosition(groupAnchor)) placer.ApplyTransform(old);
                yield return 4;
                // Time snapshot construction independently of the cached cursor path.
                var clock = System.Diagnostics.Stopwatch.StartNew();
                for (int run = 0; run < 5; run++)
                {
                    state.InvalidateLayout();
                    state.ReadSurroundings();
                }
                double rebuild = clock.Elapsed.TotalMilliseconds / 5;
                clock.Restart();
                for (int run = 0; run < 1000; run++)
                {
                    var cursor = groupAnchor.AddX(run % 9 - 4);
                    state.Align(ref cursor);
                }
                double lookup = clock.Elapsed.TotalMilliseconds;
                log.Info($"Alignment for {data.Count} buildings: snapshot {rebuild:F3} ms mean, cursor {lookup:F2} us mean.");
                state.InvalidateLayout();
                state.ReadSurroundings();
                probe = groupAnchor.AddX(1);
                state.Align(ref probe);
                Require(probe == groupAnchor && state.heldMatch == groupAnchor, "Multi-building alignment");
                state.RefreshSnap();
                Require(state.shownMatches == data.Count && state.shownTotal == data.Count && state.magnetFill == 13,
                    "Expected a full magnet for a copied group over its source");

                // Give this same anchor two contacts on one item, then add a second item.
                state.votes.Clear();
                state.counted.Clear();
                state.Vote(default, 2, true, 0);
                state.Vote(default, 2, true, 0);
                state.RefreshSnap();
                Require(state.shownMatches == 1 && state.shownTotal == data.Count && state.magnetFill is > 0 and < 13,
                    "Two ports on one item inflated magnet coverage");
                state.Vote(default, 5, false, 1);
                state.RefreshSnap();
                Require(state.shownMatches == 2, "Count did not update at the same anchor");
                state.InvalidateLayout();
                state.ReadSurroundings();
                probe = groupAnchor;
                state.Align(ref probe);
                state.RefreshSnap();
                Require(state.magnetFill == 13, "Full match did not return after refresh");
                state.Pin();
                Require(state.magnetFill == 0, "Provisional placement retained magnet fill");
                log.Info($"Magnet coverage passed for 1, 2 and {data.Count} items, duplicate ports and snapshot refresh.");
                yield return 8;
                state.UpdateSummary();
                Require(state.counters[2].Items.Count >= 2, "Multi-building matches missing");
                state.Move(0, 1, 0);
                Require(held.Transform.Position == origin.AddY(1), "Group did not move together");
                Require(!Current(held), "Stale validation accepted after nudge");
                yield return 12;
                state.UpdateSummary();
                Require(state.counters[0].Items.Count + state.counters[1].Items.Count > 0, "No conflicts after offset");
                log.Info($"Group check passed for {data.Count} buildings. Offset counts: " +
                    $"{state.counters[0].Items.Count} skipped, {state.counters[1].Items.Count} confirmation, " +
                    $"{state.counters[2].Items.Count} aligned.");

                data.Clear();
                var branch = resolver.Resolve<EntitiesManager>().GetAllEntitiesOfType<Transport>()
                    .First(t => t.IsConstructed && t.EndOutputPort.IsNotConnected
                        && t.EndOutputPort.Direction.ToTileDirection().Z == 0);
                var output = branch.EndOutputPort;
                var start = output.ExpectedConnectedPortCoord;
                var forward = output.Direction.ToTileDirection();
                Require(TransportTrajectory.TryCreateFromPivots(branch.Prototype,
                    ImmutableArray.Create(start, start + forward, start + forward + forward), -forward, forward,
                    out var extension, out var error), "Could not create extension " + error);
                data.Add(new EntityConfigData(branch.Prototype, context) { Trajectory = extension });
                Copy();
                var belt = (StaticTransportPreview)placer.m_entityPreviews.First.Key;
                var offset = start - belt.m_currentTrajectory.Pivots.First;
                old = placer.m_helper.Transform;
                var connection = old.Position + offset;
                if (placer.m_helper.SetPosition(connection)) placer.ApplyTransform(old);
                yield return 4;
                Require(state.votes.TryGetValue(connection, out var v) && v.Connections > 0,
                    "No vote for an external connection");
                probe = connection;
                state.Align(ref probe);
                Require(probe == connection && state.heldMatch.HasValue, "Endpoint alignment");
                state.RefreshSnap();
                Require(state.shownMatches == 1 && state.magnetFill == 13, "Single connected transport coverage");
                state.Pin();
                yield return 6;
                state.UpdateSummary();
                Require(state.connected.Count == 1, "Expected one external connection");
                log.Info("Transport endpoint alignment and connection checks passed.");
                var lift = resolver.Resolve<ProtosDb>().All<LiftProto>().First();
                data.Clear();
                data.Add(new EntityConfigData(lift, context) { Transform = target.Transform });
                Copy();
                Require(state.SingleLift && state.Eligible && AllowLiftInput(placer.m_liftPlacementHelper),
                    "Copied lift must allow vanilla height selection before pinning");
                state.Pin();
                var liftOrigin = placer.getHeightAnchorPosition();
                Require(!AllowLiftInput(placer.m_liftPlacementHelper) && Press(along, KbModifiers.LeftCtrl)
                    && placer.getHeightAnchorPosition() == liftOrigin + unit * ctrl && state.locked && state.CanSnap,
                    "Ctrl nudge on a fixed-height lift");
                state.ToggleNudge();
                Require(AllowLiftInput(placer.m_liftPlacementHelper), "Lift input not restored");
                log.Info("Fixed-height lift Ctrl nudge and release passed.");
                Require(placer.m_ongoingCmds.IsEmpty, "Unexpected placement command");
                log.Info("Menu, single copy, exact and nearby snap, validation, nudge, rotation and history passed.");
            }
            finally
            {
                DesignerToolkitSettings.SnapToPresent = original;
                if (placer.IsActive) placer.Deactivate();
            }
            Require(s_active == null, "Placement was not released");
            void Copy() => placer.SetEntitiesToClone(data, empty, empty,
                StaticEntityMassPlacer.ApplyConfigMode.ApplyIfNotDisabled, skipAddToHistory: true);
        }
    }
}
#endif
