// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System.Collections.Generic;
using System.Linq;
using Mafi;
using Mafi.Core.Entities.Static;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Buildings.Storages;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Blueprints;
using Mafi.Core.Entities.Static.Commands;
using Mafi.Core.Input;
using Mafi.Core.Factory.Zippers;
using Mafi.Core.Prototypes;
using Mafi.Core.UiState;
using static CoIDesignerToolkit.RegressionFixture;

namespace CoIDesignerToolkit;

internal static partial class DesignerToolkitSettings
{
    internal static IEnumerator<int> RegressionNormalization(DependencyResolver resolver)
    {
        bool prior = NormalizeSymmetricEnabled;
        var context = resolver.Resolve<BlueprintsLibrary>().m_serializationContext;
        var library = new BlueprintsLibrary(resolver.Resolve<IFileSystemHelper>(), context);
        library.TestOnly_DisableSerialization();
        var proto = resolver.Resolve<ProtosDb>().All<ZipperProto>().First(p => p.Id.Value == "Zipper_IoPortShape_Pipe");
        var empty = ImmutableArray<TileSurfaceCopyPasteData>.Empty;
        var position = new Tile3i(10, 10, 5);
        var canonical = new TileTransform(position);
        try
        {
            foreach (bool on in new[] { false, true })
            foreach (bool mirror in new[] { false, true })
            for (int angle = 0; angle < 4; angle++)
            {
                NormalizeSymmetricEnabled = on;
                var pose = new TileTransform(position, new Rotation90(angle), mirror);
                var config = new EntityConfigData(proto, context) { Transform = pose };
                config.SetPrioritizedPorts(ImmutableArray.Create(true, false, false, true, false, false, true, false));
                var target = on ? canonical : pose;
                // The independent quick-replace calculation follows each physical port edge.
                var expected = BuildingMoveOrders.Remap(config, target).GetPrioritizedPorts()!.Value;
                Require(library.TryCreateBlueprint("Balancer", ImmutableArray.Create(config), empty, empty,
                    out var blueprint, out var error, doNotNormalizePositions: true), "Capture balancer " + error);
                var captured = blueprint.Items[0];
                Require(captured.Transform == target && captured.GetPrioritizedPorts() is { } actual
                    && actual.ToArray().SequenceEqual(expected.ToArray()),
                    $"Balancer port priority changed at rotation {angle}, mirror {mirror}, normalize {on}");
            }
        }
        finally { NormalizeSymmetricEnabled = prior; }
        yield return 1;
    }

    internal static IEnumerator<int> RegressionBook(DependencyResolver resolver)
    {
        bool enabled = UseRecycleBin;
        string folderName = RecycleBinFolderName;
        try
        {
            UseRecycleBin = true;
            RecycleBinFolderName = "Discarded";
            var context = resolver.Resolve<BlueprintsLibrary>().m_serializationContext;
            var library = new BlueprintsLibrary(resolver.Resolve<IFileSystemHelper>(), context);
            library.TestOnly_DisableSerialization();
            var root = library.Root;
            var parent = library.AddNewFolder(root);
            library.RenameItem(parent, "Site");
            var child = library.AddNewFolder(parent);
            library.RenameItem(child, "Logistics");
            var sub = library.AddNewFolder(child);
            library.RenameItem(sub, "Empty");
            string path = FolderPersistence.BuildPath(child, root);
            Require(FolderPersistence.FindFolder(root, path) == child
                && FolderPersistence.FindFolder(root, path + ">missing") == child, "Remembered folder fallback");

            var proto = resolver.Resolve<ProtosDb>().All<UnitStorageProto>().First(p => p.Id.Value == "StorageUnit");
            var empty = ImmutableArray<TileSurfaceCopyPasteData>.Empty;
            EntityConfigData Storage(int x) => new(proto, context) { Transform = new TileTransform(new Tile3i(x, 30, 5)) };
            IBlueprint Add(string name)
            {
                var item = library.AddBlueprint(child, ImmutableArray.Create(Storage(10)), empty, empty).Value;
                library.RenameItem(item, name);
                return item;
            }
            var left = Add("Before");
            var old = Add("Depot");
            var right = Add("After");
            library.SetDescription(old, "Two stores");
            library.SetOverlapDeltas(old, 1, 2);
            var update = BlueprintUpdater.PrepareUpdate(library, child, old);
            var item = update(ImmutableArray.Create(Storage(10), Storage(30)), empty, empty).Value;
            Require(child.Blueprints.Count == 3 && child.Blueprints[0] == left && child.Blueprints[1] == item
                && child.Blueprints[2] == right && item.Name == "Depot" && item.Desc == "Two stores"
                && item.OverlapDeltaX == 1 && item.OverlapDeltaY == 2 && item.Items.Length == 2, "Update metadata or slot");
            var copy = BlueprintExport.BuildMarkdown(item);
            var folder = BlueprintExport.BuildFolderMarkdown(parent);
            Require(copy.StartsWith("## Depot") && copy.Contains("Two stores") && copy.Contains("|")
                && folder.Contains("| Depot | Logistics | 2 |"), "Markdown content or nested entity counts");
            var bin = root.Folders[1].Folders[0].Folders[0];
            Require(bin.Name == "Logistics" && bin.Blueprints.Count == 1 && bin.Blueprints[0].Name == "Depot_0"
                && bin.Blueprints[0].Items.Length == 1, "Recycle original version");
            library.DeleteItem(child, item);
            Require(bin.Blueprints.Count == 2 && bin.Blueprints[1].Name == "Depot_1"
                && bin.Blueprints[1].Items.Length == 2, "Recycle name collision");
            library.DeleteItem(bin, bin.Blueprints[0]);
            Require(bin.Blueprints.Count == 1 && bin.Blueprints[0].Name == "Depot_1", "Delete inside bin");
        }
        finally
        {
            UseRecycleBin = enabled;
            RecycleBinFolderName = folderName;
        }
        yield return 1;
    }
}

internal static partial class CompletedBuildingCut
{
    internal static IEnumerator<int> Regression(DependencyResolver resolver, Tile3i from)
    {
        var context = resolver.Resolve<BlueprintsLibrary>().m_serializationContext;
        var entities = resolver.Resolve<EntitiesManager>();
        var input = resolver.Resolve<IInputScheduler>();
        var proto = resolver.Resolve<ProtosDb>().All<UnitStorageProto>().First(p => p.Id.Value == "StorageUnit");
        var config = new EntityConfigData(proto, context) { Transform = new TileTransform(from) };
        var build = input.ScheduleInputCmd(new BatchCreateStaticEntitiesCmd(ImmutableArray.Create(config)));
        ILayoutEntity? Store(Tile3i at)
        {
            foreach (var b in entities.GetAllEntitiesOfType<ILayoutEntity>())
                if (b.Prototype == proto && b.Transform.Position == at && b.IsConstructed) return b;
            return null;
        }
        for (int i = 0; i < 80 && (!build.IsProcessedAndSynced || Store(from) == null); i++) yield return 1;
        var source = Store(from);
        Require(build.IsProcessedAndSynced && build.Result && source != null, $"Build source for cut: synced={build.IsProcessedAndSynced}, found={source != null}");
        var to = from.AddX(18);
        var empty = ImmutableArray<TileSurfaceCopyPasteData>.Empty;
        var order = new BuildingMoveOrders.Order(empty, empty);
        var cut = new CutEntitiesForPasteCmd(ImmutableArray.Create(source!.Id), ImmutableArray<TransportCutRange>.Empty);
        s_selectingCut = order;
        try { ScheduleCut(input, cut); }
        finally { s_selectingCut = null; }
        for (int i = 0; i < 80 && !cut.IsProcessedAndSynced; i++) yield return 1;
        Require(cut.IsProcessedAndSynced && cut.Result && order.Accepted && order.Source.Length == 1, "Cut not accepted");
        var copy = order.Source[0].CreateCopy();
        copy.Transform = new TileTransform(to);
        s_orders!.Confirm(order, ImmutableArray.Create(copy), empty, empty);
        for (int i = 0; i < 80 && Store(to) == null; i++) yield return 1;
        Require(order.Confirmed && Store(to) != null && Store(from) == null, "Move failed " + order.Blocked);
        UndoManager.RequestRegressionUndo(2);
        for (int i = 0; i < 80 && Store(from) == null; i++) yield return 1;
        Require(Store(to) == null && Store(from) != null, "Undo cut did not restore the source");
    }
}
