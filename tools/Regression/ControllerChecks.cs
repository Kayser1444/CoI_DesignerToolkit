// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System.Collections.Generic;
using System.Linq;
using Mafi;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core.Factory.Transports;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using static CoIDesignerToolkit.RegressionFixture;

namespace CoIDesignerToolkit;

// Compiled into the opt-in test assembly only. Use production controllers and state transitions.
internal static partial class DesignerToolkitSettings
{
    internal static void RegressionBuild(bool enabled) => SetInstantBuildMode(enabled);
}

internal sealed partial class UndoManager
{
    internal static int RegressionDepth
    {
        get
        {
            var undo = s_instance!;
            lock (undo.m_lock) return undo.m_undoStack.Count;
        }
    }

    internal static void RequestRegressionUndo(int records = 1)
    {
        var undo = s_instance!;
        lock (undo.m_lock)
        {
            Require(undo.m_undoStack.Count == records, $"Expected {records} undo records, found {undo.m_undoStack.Count}");
            undo.m_pendingUndo = true;
        }
    }
}

internal static partial class TransportTierMatching
{
    internal static void Regression(Transport[] pipes)
    {
        var first = pipes[0].Prototype;
        var last = pipes[3].Prototype;
        Require(InSameFamily(first, last) && PickTier(first, pipes[1], pipes[3]) == last
            && PickTier(first, pipes[3], pipes[1]) == last && PickTier(first, null, pipes[2]) == pipes[2].Prototype,
            "Tier selection and endpoint order");
    }
}

internal sealed partial class ResearchSimulation
{
    internal static IEnumerator<int> Regression()
    {
        var sim = s_current!;
        var completed = sim.m_research.ResearchedNodes.Count;
        var node = sim.m_research.AllNodes.ToArray().First(n => sim.ActionFor(n) == SuppressionAction.Suppress
            && n.Children.Any(c => c.TimesResearched > 0 && !c.AnyParentCanUnlock));
        try
        {
            sim.Toggle(node);
            Require(Active == sim && sim.m_disabled.Count >= 2 && sim.m_locked.Count > 0
                && sim.ActionFor(node) == SuppressionAction.Restore, "Dependent research was not suppressed");
            yield return 2;
            sim.Toggle(node);
            Require(Active == null && sim.m_locked.Count == 0 && sim.m_research.ResearchedNodes.Count == completed,
                "Restore changed permanent research");
        }
        finally { sim.Reset(); }
    }
}

internal sealed partial class RulerTool
{
    internal IEnumerator<int> Regression(Tile2i start)
    {
        void Drag(Tile2i from, Tile2i to, bool shift = false)
        {
            UpdatePointer(from, true, true, false, false, shift);
            UpdatePointer(to, false, true, false, false, shift);
            UpdatePointer(to, false, false, true, false, shift);
        }
        var end = new Tile2i(start.X + 3, start.Y + 4);
        var prior = DesignerToolkitSettings.RulerNumbers;
        Activate();
        try
        {
            DesignerToolkitSettings.RegressionRulerLengths(DesignerToolkitSettings.RulerNumberMode.Center);
            Drag(start, end);
            for (int frame = 0; frame < 20 && m_lastEdited?.LengthText == null; frame++) yield return 1;
            Require(m_lastEdited is { XText: "3", YText: "4", LengthText: "5" }, $"Triangle length labels {m_lastEdited?.XText}/{m_lastEdited?.YText}/{m_lastEdited?.LengthText}, camera={m_labels?.WorldCamera}, enabled={DesignerToolkitSettings.RulerNumbers}");
            DesignerToolkitSettings.RegressionRulerLengths(DesignerToolkitSettings.RulerNumberMode.Inclusive);
            yield return 3;
            Require(m_lastEdited is { XText: "4", YText: "5" } &&
                m_lastEdited.LengthText == System.Math.Sqrt(41).ToString("0.##", Mafi.Localization.LocalizationManager.CurrentCultureInfo), "Inclusive labels");
            DesignerToolkitSettings.RegressionRulerLengths(DesignerToolkitSettings.RulerNumberMode.Center);
            var text = m_values.GetText().Value;
            var length = 5d.ToString("0.00", Mafi.Localization.LocalizationManager.CurrentCultureInfo);
            Require(m_lastEdited?.Span.Length == 5 && text.Contains("X 3") && text.Contains("Y 4")
                && text.Contains(BdtLocalization.RulerDistance.Format(length).Value)
                && text.Contains(BdtLocalization.RulerFootprint.Format("4", "5").Value)
                && m_hint.GetText().Value == BdtLocalization.RulerEdit.TranslatedString,
                "Diagonal measurement or edit hint");
            var far = new Tile2i(start.X + 10, start.Y);
            Drag(end, far);
            Require(m_lastEdited?.Span.Length == 10 && m_lastEdited?.Span.Start == start, "Resize");
            Drag(new Tile2i(start.X+5, start.Y), new Tile2i(start.X+5, start.Y+4));
            var moved = new Tile2i(start.X, start.Y+4);
            Require(m_lastEdited?.Span.Start == moved && m_lastEdited?.Span.Length == 10, "Move guide from line");
            UpdatePointer(moved, true, true, false, false, false);
            UpdatePointer(end, false, true, false, false, false);
            UpdatePointer(null, false, false, false, true, false);
            Require(m_lastEdited?.Span.Start == moved && m_lastEdited?.Span.Length == 10 && m_grip == null, "Cancel");
            Deactivate();
            yield return 2;
            Require(!m_active && m_lastEdited?.Span.Start == moved, "Park");
            Require(m_lastEdited is { LengthText: "10", XText: null, YText: null }, "Parked straight length");
            Activate();
            Drag(moved, start, true);
            Require(m_lastEdited?.Span.Start == start && m_lastEdited?.Span.End == far, "Shift endpoint move");
            var first = m_lastEdited;
            Drag(moved, new Tile2i(start.X, start.Y - 2));
            Require(m_guides.Count == 2 && FindGuide(start) == first, "Older endpoint beats crossing line");
            Hover(far);
            Require(m_selected == first && m_values.GetText().Value.Contains("X 10"), "Hover older measurement");
            Deactivate();
            Activate();
            Require(m_guides.Count == 2 && m_selected == null, "Park both guides");
            UpdatePointer(start, false, false, false, true, false);
            Require(m_guides.Count == 1 && m_guides[0].Span.Start == moved, "Remove only the endpoint owner");
            Drag(far, start);
            UpdatePointer(end, true, true, false, false, false);
            UpdatePointer(null, false, false, false, true, true);
            Require(m_guides.Count == 2 && m_selected == null, "Cancel new guide before clear");
            Deactivate();
            Activate();
            Require(!HandleClearShortcut(true, false, true, false) && m_guides.Count == 2, "Dialog protects parked rulers");
            Require(HandleClearShortcut(true, false, true, true) && m_guides.Count == 0,
                "Shift-right press clears both immediately after reopening without a terrain hit");
            Require(HandleClearShortcut(false, true, false, true) && m_active,
                "Releasing Shift first does not exit the ruler");
            Require(!HandleClearShortcut(false, true, false, true), "Consume only one release");
            Require(m_guides.Count == 0 && m_lastEdited == null && m_hint.GetText().Value == BdtLocalization.RulerDraw.TranslatedString, "Clear");
        }
        finally
        {
            DesignerToolkitSettings.RegressionRulerLengths(prior);
            if (m_active) Deactivate();
        }
    }
}
