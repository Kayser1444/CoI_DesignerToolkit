#if DEBUG
// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CoI.AutoHelpers.BlueprintUI;
using CoI.AutoHelpers.Logging;
using Mafi;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Buildings.Farms;
using Mafi.Core.Console;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Blueprints;
using Mafi.Core.GameLoop;
using Mafi.Core.Terrain;
using Mafi.Core.UiState;
using Mafi.Unity.InputControl;
using Mafi.Unity.Ui.Blueprints;
using Mafi.Unity.UiStatic;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;

namespace CoIDesignerToolkit;

/// <summary>Exercise the real Library tab against a fresh memory-only model in a paused test game.</summary>
internal sealed class BlueprintLibraryFixture
{
    private static readonly ModLogger s_log = new("BDT.LibraryFixture");
    private readonly DependencyResolver m_resolver;
    private bool m_running;

    internal BlueprintLibraryFixture(DependencyResolver resolver) => m_resolver = resolver;

    [ConsoleCommand(true, true, "Verify Library on a paused test world. Use capture for a screenshot and native export samples.", "bdt_library_fixture")]
    private void Run(string mode = "")
    {
        if (m_running) return;
        var events = m_resolver.Resolve<IGameLoopEvents>();
        var steps = Exercise(mode == "capture");
        int next = 0;
        m_running = true;
        events.SyncUpdate.AddNonSaveable(this, Advance);

        void Advance(GameTime time)
        {
            if (UnityEngine.Time.frameCount < next) return;
            try
            {
                Check(time.IsGamePaused, "Pause the test game before running this fixture.");
                if (steps.MoveNext()) { next = UnityEngine.Time.frameCount + steps.Current; return; }
                s_log.Info("Library fixture OK");
            }
            catch (Exception ex) { s_log.Exception(ex, "Library fixture FAIL"); }
            events.SyncUpdate.RemoveNonSaveable(this, Advance);
            m_running = false;
            steps.Dispose();
        }
    }

    private static void Check(bool ok, string error)
    {
        if (!ok) throw new InvalidOperationException(error);
    }

    internal IEnumerator<int> Exercise(bool capture)
    {
        var controller = m_resolver.Resolve<BlueprintsWindow.Controller>();
        Check(!controller.IsActive && !controller.Context.InputManager.ActiveControllers.Any(c => c.Config.Group == ControllerGroup.Tool),
            "Close tools and the book before running this fixture.");
        var window = controller.Window;
        var tabs = window.m_tabs;
        int original = tabs.ActiveTabIndex ?? 0;
        var output = capture ? Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),
            "BDT-Library-" + Guid.NewGuid().ToString("N"))).FullName : null;
        controller.ActivateSelf();
        try
        {
            tabs.SwitchToTab(0);
            yield return 6;
            var tab = CheckNativeBook(controller, output);
            tabs.Body.SetChildren(tab);
            try
            {
                yield return 8;
                var detail = tab.m_blueprintDetail;
                var dimensions = SingleControl<BlueprintSizeSection>(detail.AllChildren);
                var selected = detail.Item;
                ResearchSimulation.RefreshLibrary(tab);
                yield return 6;
                Check(detail.Item == selected && dimensions == SingleControl<BlueprintSizeSection>(detail.AllChildren),
                    "Research refresh changed the selection or duplicated Dimensions.");
                CheckLayout("Library", detail.AllChildren, SingleControl<BlueprintMoveControls>(detail.AllChildren));
                if (output != null)
                {
                    var path = Path.Combine(output, "library.png");
                    s_log.Info("Library fixture output " + output);
                    UnityEngine.ScreenCapture.CaptureScreenshot(path, 1);
                    for (int i = 0; i < 60 && !File.Exists(path); i++) yield return 1;
                    Check(File.Exists(path) && new FileInfo(path).Length > 0, "Start with a visible game window for screenshots.");
                }
            }
            finally
            {
                tab.clearSelectedItem();
                tabs.Body.SetChildren(window.m_libraryTab);
            }
        }
        finally
        {
            window.ChildWindow.ValueOrNull?.CloseNoFade();
            tabs.SwitchToTab(original);
            controller.DeactivateSelf();
        }
    }

    // Each consumer compiles its own copy. OfType<T> alone misses duplicate rows from another assembly.
    private static T SingleControl<T>(IEnumerable<UiComponent> children) where T : UiComponent =>
        (T)children.Single(c => c.GetType().FullName == typeof(T).FullName);

    private static void CheckDimensions(IEnumerable<UiComponent> children, int x, int y, int height)
    {
        var dimensions = SingleControl<BlueprintSizeSection>(children);
        Check(dimensions.AllChildren.First() is Label heading
            && heading.GetText().Value == BdtLocalization.BlueprintDimensions.TranslatedString, "Missing Dimensions heading.");
        var values = dimensions.AllChildren.OfType<Row>().Single().AllChildren.OfType<BookStat>()
            .Select(pair => pair.AllChildren.OfType<Label>().Single().GetText().Value);
        Check(values.SequenceEqual(new[] { $"{x} × {y}", height.ToString() }),
            "Unexpected footprint or vertical span in the blueprint detail.");
    }

    private static void CheckLayout(string view, IEnumerable<UiComponent> children, BlueprintMoveControls moves)
    {
        var box = moves.Move.WorldBound;
        Check(box.width > 0 && box.width == box.height && moves.AllChildren.All(b =>
            b.WorldBound.size == box.size && b.WorldBound.yMin == box.yMin && b.ExistingTooltip.HasValue),
            "Move controls need matching square bounds, alignment and tooltips.");
        float scale = UiScaleHelper.GetCurrentScaleFloat();
        foreach (var button in moves.AllChildren.OfType<ButtonIcon>())
        {
            var face = button.WorldBound;
            var icon = button.Icon.WorldBound;
            var offset = (icon.center - face.center) * scale;
            Check(Math.Abs(offset.x) <= 1 && Math.Abs(offset.y) <= 1
                && icon.width >= face.width * 0.8f && icon.height >= face.height * 0.8f
                && icon.width <= face.width && icon.height <= face.height,
                $"Move icon misplaced at scale {scale}. Button {face}, icon {icon}.");
        }
        s_log.Info($"[Library fixture] {view} Move button {box.size * scale}, icon {moves.Move.Icon.WorldBound.size * scale} pixels at scale {scale}.");
        var dimensions = SingleControl<BlueprintSizeSection>(children);
        var editorTop = children.OfType<BlueprintDetailBase.DescriptionEditor>().Single().WorldBound.yMin;
        var stats = dimensions.AllChildren.OfType<Row>().Single().AllChildren.OfType<BookStat>().ToArray();
        Check(stats.Length == 2, $"{view} needs both footprint and height.");
        foreach (var pair in stats)
        {
            var stat = pair.AllChildren.OfType<Icon>().Single();
            var icon = stat.WorldBound;
            Check(stat.ExistingTooltip.HasValue && Math.Abs((icon.height - 25) * scale) <= 1
                && Math.Abs((icon.width - 25) * scale) <= 1 && icon.yMax < dimensions.WorldBound.yMax
                && icon.yMax < editorTop, $"{view} dimension icon misplaced or missing its tooltip. Icon {icon}, editor {editorTop}.");
        }
    }

    private BlueprintsLibraryTab CheckNativeBook(BlueprintsWindow.Controller controller, string? output)
    {
        var window = controller.Window;
        var farm = window.ProtosDb.All<FarmProto>().First(p => p.IsUnlockedAndAvailable);
        var context = m_resolver.Resolve<BlueprintsLibrary>().m_serializationContext;
        var empty = ImmutableArray<TileSurfaceCopyPasteData>.Empty;
        var size = farm.Layout.LayoutSize;
        // Disable file access before the native tab first asks for Root.
        var library = new BlueprintsLibrary(m_resolver.Resolve<IFileSystemHelper>(), context);
        library.TestOnly_DisableSerialization();
        var tab = new BlueprintsLibraryTab(window, controller, m_resolver.Resolve<BlueprintCreationController>(),
            library, controller.m_unlockedProtosDb, m_resolver.Resolve<TerrainManager>(), window.m_libraryTab.m_shortcuts,
            new HudStateManager());
        var root = (BlueprintsFolder)library.Root;
        tab.setFolder(root);
        Check(!tab.m_folderDetail.AllChildren.OfType<BlueprintMoveControls>().Any(), "Root offered move controls.");
        var first = library.AddNewFolder(root);
        var second = library.AddNewFolder(root);

        // A detached tab needs the grid refresh normally driven by the UI observer.
        BlueprintMoveControls Refresh(IBlueprintItem expected)
        {
            tab.updateItems(tab.CurrentFolder.Folders, tab.CurrentFolder.Blueprints, tab.m_searchBox.GetText().Trim());
            var detail = tab.m_detailHost.AllChildren.OfType<BlueprintDetailBase>().Single();
            Check(detail.Item == expected && tab.m_selectedItem.HasValue, "Library selection changed after a move.");
            return SingleControl<BlueprintMoveControls>(detail.AllChildren);
        }

        BlueprintSizeSection? previous = null;
        foreach (var rotation in new[] { Rotation90.Deg0, Rotation90.Deg90, Rotation90.Deg180 })
        {
            var config = new EntityConfigData(farm, context)
                { Transform = new TileTransform(new Tile3i(32, 32, 5), rotation, true) };
            var blueprint = new Blueprint("Fixture", ImmutableArray.Create(config), empty, empty, context);
            root.TryAdd(blueprint);
            tab.NavigateToItem(blueprint);
            Refresh(blueprint);
            var section = SingleControl<BlueprintSizeSection>(tab.m_blueprintDetail.AllChildren);
            Check(previous == null || section == previous, "Building dimensions were replaced on reselection.");
            previous = section;
            var operations = tab.m_blueprintDetail.AllChildren.OfType<Column>().Single(c =>
                c.AllChildren.FirstOrDefault() is Label label
                && label.GetText().Value == BdtLocalization.BlueprintOperationalCost.TranslatedString);
            var workerTile = operations.AllChildren.OfType<Row>().Single().AllChildren.OfType<Column>().First();
            Check(farm.Costs.Workers > 0 && workerTile.AllChildren.OfType<Label>().Single().GetText().Value
                == farm.Costs.Workers.ToString(), "Operational worker count changed on selection.");
            CheckDimensions(tab.m_blueprintDetail.AllChildren, rotation == Rotation90.Deg90 ? size.Y : size.X,
                rotation == Rotation90.Deg90 ? size.X : size.Y, size.Z - farm.Layout.LayoutMinHeight.Value);
        }
        var selected = root.Blueprints[0];
        tab.NavigateToItem(selected);
        var controls = Refresh(selected);
        Check(!controls.Earlier.ButtonElement.enabledSelf, "First blueprint could cross into folders.");
        controls.Later.clicked();
        controls = Refresh(selected);
        Check(root.Blueprints[1] == selected && controls.Later.ButtonElement.enabledSelf,
            "One click should move the first blueprint to the middle.");
        controls.Later.clicked();
        controls = Refresh(selected);
        Check(root.Blueprints[2] == selected && !controls.Later.ButtonElement.enabledSelf,
            "The last blueprint could move past its group.");
        controls.Earlier.clicked();
        controls = Refresh(selected);
        Check(root.Blueprints[1] == selected, "One click should move the last blueprint to the middle.");
        controls.Earlier.clicked();
        Refresh(selected);
        tab.NavigateToItem(first);
        Refresh(first).Later.clicked();
        Check(root.Blueprints[0] == selected && root.Folders[1] == first, "Library reorder changed the wrong item.");
        Refresh(first).Earlier.clicked();
        Refresh(first);
        tab.NavigateToItem(selected);
        Refresh(selected).Move.clicked();
        var picker = (MovePicker<IBlueprintsFolder>)window.ChildWindow.Value;
        Check(!picker.Confirm.ButtonElement.enabledSelf, "Picker allowed moving into the current folder.");
        picker.Folders.AllChildren.OfType<ButtonIconText>().First().clicked();
        picker.CloseNoFade();
        Check(root.Blueprints[0] == selected && first.Blueprints.Count == 0, "Cancel moved a blueprint.");
        controls = SingleControl<BlueprintMoveControls>(tab.m_blueprintDetail.AllChildren);
        controls.Move.clicked();
        picker = (MovePicker<IBlueprintsFolder>)window.ChildWindow.Value;
        picker.Folders.AllChildren.OfType<ButtonIconText>().First().clicked();
        picker.Confirm.clicked();
        Refresh(selected);
        tab.NavigateToItem(first);
        Refresh(first).Move.clicked();
        picker = (MovePicker<IBlueprintsFolder>)window.ChildWindow.Value;
        picker.Folders.AllChildren.OfType<ButtonIconText>().Single().clicked();
        picker.Confirm.clicked();
        Refresh(first);
        Check(tab.CurrentFolder == second && root.Folders.Count == 1 && second.Folders[0] == first
            && first.Blueprints[0] == selected, "Library move lost a subtree or failed to follow the selection.");
        tab.setFolder(first);
        Check(!tab.m_folderDetail.AllChildren.OfType<BlueprintMoveControls>().Any(), "Current folder offered move controls.");
        tab.updateItems(first.Folders, first.Blueprints, "");
        tab.onItemSelected(tab.m_allItems[0]);
        Check(!tab.m_folderDetail.AllChildren.OfType<BlueprintMoveControls>().Any(), "Up tile offered to move its parent.");
        tab.setFolder(root);
        tab.updateItems(root.Folders, root.Blueprints, "Fixture");
        tab.onItemSelected(tab.m_allItems.AsEnumerable().OfType<BlueprintsLibraryTab.BlueprintTile>()
            .Single(tile => tile.Blueprint == selected));
        controls = SingleControl<BlueprintMoveControls>(tab.m_blueprintDetail.AllChildren);
        Check(!controls.Earlier.ButtonElement.enabledSelf && !controls.Later.ButtonElement.enabledSelf,
            "A nested search result used the wrong folder for reordering.");
        // Only native operations have run. The two exports must be readable by the game's own parser.
        Check(root.Folders.Count == 1 && root.Blueprints.Count == 2, "Move created a recycle bin or lost a sibling.");
        var building = library.ConvertToString(selected);
        var folder = library.ConvertToString(second);
        Check(library.TryParseFromString(building, out var error, out var parsed) && parsed is IBlueprint leaf
            && leaf.Items.Length == 1 && leaf.Items[0].Prototype.ValueOrNull == farm, "Building export failed. " + error);
        Check(library.TryParseFromString(folder, out error, out parsed) && parsed is IBlueprintsFolder tree
            && tree.Folders[0].Blueprints[0].Items[0].Prototype.ValueOrNull == farm, "Folder export failed. " + error);
        if (output != null)
        {
            File.WriteAllText(Path.Combine(output, "building.txt"), building);
            File.WriteAllText(Path.Combine(output, "folder.txt"), folder);
        }
        tab.clearSelectedItem();
        tab.NavigateToItem(selected);
        return tab;
    }
}
#endif
