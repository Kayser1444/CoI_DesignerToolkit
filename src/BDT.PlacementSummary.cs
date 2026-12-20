// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System.Collections.Generic;
using Mafi;
using Mafi.Core;
using Mafi.Localization;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Static;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.InputControl;
using Mafi.Unity.InputControl.Factory;
using Mafi.Unity.Ui.Hud;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Library;
using UnityEngine;
using L = CoIDesignerToolkit.BdtLocalization;

namespace CoIDesignerToolkit;

internal sealed partial class PlacementSession
{
    private sealed class Counter
    {
        public readonly ToolboxItem Button;
        public readonly List<int> Items = new();
        public int Next, Shown = -1;

        public Counter(ToolboxItem button, ColorRgba color)
        {
            Button = button;
            ((ButtonText)button.m_btn).Label.Color(color).FontBold();
        }

        public void Update()
        {
            if (Shown == Items.Count) return;
            Shown = Items.Count;
            ((ButtonText)Button.m_btn).Label.Value(Shown.ToString().AsLoc());
            Button.m_btn.Enabled(Shown != 0);
        }
    }

    private readonly Counter[] counters = new Counter[3];
    private bool summaryVisible;
    private TileTransform summaryPose;
    private int selectedItem = -1, selectedGroup;
    private float showUntil, checkingUntil;

    private void CreateSummary()
    {
        Add(0, L.PlacementSkipped, new ColorRgba(255, 95, 92));
        Add(1, L.PlacementConfirm, new ColorRgba(255, 210, 72));
        Add(2, L.PlacementMatches, new ColorRgba(107, 230, 131));

        void Add(int group, LocStr tooltip, ColorRgba color)
        {
            var item = new ToolboxItem(() => KeyBindings.Unbound, "0".AsLoc(), () => Cycle(group));
            p.m_toolbox.addEntry(item, tooltip.AsFormatted);
            p.m_toolbox.SetEntryVisible(item, false);
            counters[group] = new Counter(item, color);
        }
    }

    private void ClearSummary()
    {
        if (!summaryVisible) return;
        selectedItem = -1;
        summaryVisible = false;
        checkingUntil = 0;
        foreach (var counter in counters)
        {
            counter.Items.Clear();
            counter.Next = 0;
            p.m_toolbox.SetEntryVisible(counter.Button, false);
        }
    }

    private void UpdateSummary()
    {
        if (!summaryVisible || summaryPose != fixedPose)
        {
            selectedItem = -1;
            foreach (var counter in counters)
            {
                counter.Next = 0;
                if (!summaryVisible) p.m_toolbox.SetEntryVisible(counter.Button, true);
            }
            summaryPose = fixedPose;
            summaryVisible = true;
        }

        bool pending = false;
        foreach (var counter in counters) counter.Items.Clear();
        for (int i = 0; i < p.m_entityPreviews.Count; i++)
        {
            var preview = p.m_entityPreviews[i].Key;
            if (!Current(preview)) { pending = true; continue; }
            var result = preview.ValidationResult!.Value;
            int group = PlacementRules.Category(result.IsError, result.IsSuppressedError,
                preview.ReplacementStatus.NeedsConfirmation, IsMatch(preview) || (contactPose == fixedPose && (equivalents.Contains(i) || connected.ContainsKey(i))));
            if (group >= 0) counters[group].Items.Add(i);
        }
        foreach (var counter in counters) counter.Update();
        if (checkingUntil > 0 && Time.unscaledTime < checkingUntil && pending)
            p.m_cursorMessage.MessageInfo(L.CheckingPlacement.AsFormatted);
        else checkingUntil = 0;
        if (selectedItem >= 0 && Time.unscaledTime < showUntil && counters[selectedGroup].Items.Contains(selectedItem))
            ShowReason();
    }

    private static bool IsMatch(IStaticEntityPreview preview) =>
        preview.ReplacementStatus.HasValue || preview is LayoutEntityPreview { IsResultIdentity: true }
        || preview is StaticTransportPreview transport && transport.m_previewSpec?.ReadyState
            is TransportPreviewSpec.State.Identity or TransportPreviewSpec.State.Replacement;

    private void Cycle(int group)
    {
        if (!locked || !summaryVisible) return;
        var counter = counters[group];
        if (counter.Items.Count == 0) return;
        selectedGroup = group;
        selectedItem = counter.Items[counter.Next % counter.Items.Count];
        counter.Next = (counter.Next + 1) % counter.Items.Count;
        var preview = p.m_entityPreviews[selectedItem].Key;
        if (!Current(preview)) return;
        Tile3i position = p.m_helper.Transform.Position;
        if (preview is LayoutEntityPreview layout) position = layout.Transform.Position;
        if (preview is StaticTransportPreview belt)
        {
            var path = belt.m_currentTrajectory.Pivots;
            position = path[path.Length / 2];
        }
        if (group == 2 && connected.TryGetValue(selectedItem, out var port)) position = port.At;
        p.m_cameraController.PanTo(position.Xy.CornerTile2f);
        showUntil = Time.unscaledTime + 3;
        ShowReason();
    }

    private void ShowReason()
    {
        var preview = p.m_entityPreviews[selectedItem].Key;
        var validation = preview.ValidationResult!.Value;
        var status = preview.ReplacementStatus;
        if (validation.IsError)
        {
            var error = validation.ErrorMessageForPlayer;
            if (selectedGroup == 0) p.m_cursorMessage.MessageError(error);
            else p.m_cursorMessage.MessageWarning(L.PlacementOverride.Format(error));
        }
        else if (selectedGroup == 1 && status.ReplacedEntity.HasValue)
        {
            var title = status.ReplacedEntity.Value.GetTitle();
            p.m_cursorMessage.MessageWarning(status.IsMove ? Tr.MovingStructure_Disclaimer.Format(title)
                : Tr.ReplacingStructure_Disclaimer.Format(title));
        }
        else if (connected.TryGetValue(selectedItem, out var port))
            p.m_cursorMessage.MessageInfo(L.PlacementConnection.Format(port.Name));
        else p.m_cursorMessage.MessageInfo(L.PlacementAligned.AsFormatted);
    }
}
