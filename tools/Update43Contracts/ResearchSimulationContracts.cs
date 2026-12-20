using System.Reflection;
using System.Runtime.CompilerServices;
using Mafi;
using Mafi.Collections;
using Mafi.Collections.ImmutableCollections;
using Mafi.Collections.ReadonlyCollections;
using Mafi.Core;
using Mafi.Core.Buildings.Cargo.Modules;
using Mafi.Core.Buildings.Farms;
using Mafi.Core.Buildings.OreSorting;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Static.Commands;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Factory.Machines;
using Mafi.Core.Factory.Recipes;
using Mafi.Core.Game;
using Mafi.Core.Products;
using Mafi.Core.Prototypes;
using Mafi.Core.Research;
using Mafi.Core.UnlockingTree;
using Mafi.Core.Vehicles;
using Mafi.Unity.InputControl;
using Mafi.Unity.Ui.Controllers.LayoutEntityPlacing;

public static partial class Program
{
    // Load the generic fixture only after Main installs the game assembly resolver.
    private static class ResearchFixture
    {
        internal static void Run(string mod)
        {
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            const BindingFlags statics = BindingFlags.Static | BindingFlags.NonPublic;
            var assembly = Assembly.LoadFrom(mod);
            var simulation = assembly.GetType("CoIDesignerToolkit.ResearchSimulation", true)!;
            var settings = assembly.GetType("CoIDesignerToolkit.DesignerToolkitSettings", true)!;
            var difficulty = Empty<GameDifficultyConfig>();
            var db = new ProtosDb();
            var ui = Empty<UnlockedProtosDbForUi>();
            var unlocked = new Set<Proto>();
            Set(ui, "m_unlockedProtos", unlocked);
            var context = ConfigContext(db);
            var research = Empty<ResearchManager>();
            var completed = new Lyst<ResearchNode>();
            Set(research, "m_researchedNodes", completed);

            static T Empty<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
            T Register<T>(T proto, string name) where T : Proto
            {
                Set(proto, "<Id>k__BackingField", new Proto.ID(name));
                Set(proto, "<IsUnlocked>k__BackingField", true);
                unlocked.Add(proto);
                if (proto is MachineProto machine)
                {
                    Set(machine, "<Upgrade>k__BackingField", new UpgradeData(machine));
                    Set(machine, "<Layout>k__BackingField", Empty<EntityLayout>());
                    Set(machine, "m_recipes", new Lyst<RecipeProto>());
                }
                return db.Add(proto);
            }
            ResearchNode Node(string name, params IProto[] grants)
            {
                var proto = Register(Empty<ResearchNodeProto>(), name);
                Set(proto, "<Units>k__BackingField", grants.Select(p => (IUnlockNodeUnit)new ProtoUnlock(p)).ToImmutableArray());
                var node = new ResearchNode(proto) { TimesResearched = 1 };
                Set(node, "<State>k__BackingField", ResearchNodeState.Researched);
                Set(node, "<Children>k__BackingField", ImmutableArray<ResearchNode>.Empty);
                completed.Add(node);
                return node;
            }

            var low = Register(Empty<MachineProto>(), "Low");
            var mid = Register(Empty<MachineProto>(), "Mid");
            var high = Register(Empty<MachineProto>(), "High");
            low.Upgrade.SetNextTier(mid);
            mid.Upgrade.SetNextTier(high);
            var unique = Register(Empty<MachineProto>(), "Unique");

            RecipeProto Stage(string id, ProductProto output, int quantity)
            {
                var stage = Register(Empty<RecipeProto>(), id);
                Set(stage, "AllInputs", ImmutableArray<RecipeInput>.Empty);
                Set(stage, "AllOutputs", ImmutableArray.Create(new RecipeOutput(output, quantity.Quantity())));
                return stage;
            }

            // Microchip stages have different recipe IDs and batch sizes on each tier.
            var stageA = Register(Product("StageA"), "StageA");
            var stageB = Register(Product("StageB"), "StageB");
            var highA = Stage("HighA", stageA, 2);
            var highB = Stage("HighB", stageB, 2);
            var lowA = Stage("LowA", stageA, 1);
            var lowB = Stage("LowB", stageB, 1);
            var shared = Register(Product("Shared"), "Shared");
            var exclusive = Register(Product("Exclusive"), "Exclusive");
            var recipe = Stage("HighOnly", exclusive, 1);
            Set(low, "m_recipes", new Lyst<RecipeProto> { lowA, lowB });
            Set(high, "m_recipes", new Lyst<RecipeProto> { highA, highB, recipe });
            var stageBResearch = Node("StageBResearch", lowB);
            var corn = Register(Empty<CropProto>(), "Corn");
            var potato = Register(Empty<CropProto>(), "Potato");
            var rotation = Register(Empty<TechnologyProto>(), IdsCore.Technology.CropRotation.Value);
            var computing = Register(Product(IdsCore.Products.Computing.Value), IdsCore.Products.Computing.Value);
            var trucks = Register(Empty<VehicleGroupProto>(), "LargeTrucks");
            var pickups = Register(Empty<VehicleGroupProto>(), "Pickups");
            var restrictions = Node("Settings", corn, computing, trucks);
            var noRotation = Node("NoRotation", rotation);
            var a = Node("A", mid, shared, exclusive, recipe);
            var b = Node("B", shared);
            var both = Node("Both", high, highA, highB);
            var either = Node("Either", unique);
            Set(either.Proto, "AnyParentCanUnlock", true);
            foreach (var parent in new[] { a, b })
                Set(parent, "<Children>k__BackingField", ImmutableArray.Create(both, either));
            foreach (var child in new[] { both, either })
                Set(child, "<Parents>k__BackingField", ImmutableArray.Create(a, b));
            Set(research, "<AllNodes>k__BackingField", completed.ToImmutableArray());

            var item = new EntityConfigData(high, context)
            {
                Recipes = ImmutableArray.Create(highB, recipe, highA),
                AssignedProducts = ImmutableArray.Create(shared, exclusive)
            };
            item.SetProductAssignedToDepotModule(exclusive);
            item.SetProductsToNotify(ImmutableArray.Create(shared, exclusive));
            var settingsItem = new EntityConfigData(unique, context);
            settingsItem.SetCropSchedule(ImmutableArray.Create<Option<CropProto>>(potato, corn, Option.None, potato));
            settingsItem.SetProtoArray<VehicleGroupProto>("AllowedTruckGroups", ImmutableArray.Create(pickups, trucks));
            settingsItem.SetOptionProtoArray<ProductProto>("AssignedFuel", ImmutableArray.Create<Option<ProductProto>>(exclusive, shared));
            settingsItem.SetInt("ComputingBoostStep", 2);
            var source = ImmutableArray.Create(item, settingsItem).AsIndexable;
            var sim = simulation.GetConstructors(instance).Single().Invoke(new object[] { research, context });
            var current = simulation.GetField("s_current", statics)!;
            var config = settings.GetField("s_difficultyConfig", statics)!;
            var previous = config.GetValue(null);
            void Toggle(ResearchNode node) => simulation.GetMethod("Toggle", instance)!.Invoke(sim, new object[] { node });
            string ActionFor(ResearchNode? node) =>
                simulation.GetMethod("ActionFor", instance)!.Invoke(sim, new object?[] { node })!.ToString()!;
            IIndexable<EntityConfigData> Placement() => (IIndexable<EntityConfigData>)simulation
                .GetMethod("ForPlacement", statics)!.Invoke(null, new object[] { source, ui })!;
            bool Blueprint(bool normalized, StaticEntityMassPlacer.ApplyConfigMode mode, bool removal = false) =>
                (bool)simulation.GetMethod("IsBlueprint", statics)!.Invoke(null, new object[] { normalized, mode, removal })!;
            var placer = Empty<StaticEntityMassPlacer>();
            bool CanSwitch(Proto target, StaticEntityMassPlacer cursor) => (bool)simulation.GetMethod("CanSwitchTier", statics)!
                .Invoke(null, new object[] { ui, target, cursor })!;
            List<RecipeProto>? Defaults(params RecipeProto[] locked) => (List<RecipeProto>?)simulation
                .GetMethod("DefaultRecipes", statics)!.Invoke(null, new object[] { low, new HashSet<IProto>(locked) });
            BatchCreateStaticEntitiesCmd Click(StaticEntityMassPlacer cursor, bool apply) =>
                (BatchCreateStaticEntitiesCmd)simulation.GetMethod("CaptureDefaults", statics)!.Invoke(null,
                    new object[] { new BatchCreateStaticEntitiesCmd(ImmutableArray.Create(item.CreateCopy(), settingsItem.CreateCopy()),
                        applyConfiguration: apply), cursor })!;
            HashSet<IProto>? PlacementLocks(BatchCreateStaticEntitiesCmd batch) => (HashSet<IProto>?)simulation
                .GetMethod("PlacementLocks", statics)!.Invoke(null, new object[] { batch });
            // A runtime mouse click can consist solely of down/up, without a ContextClickEvent.
            var inputType = simulation.GetNestedType("ResearchClick", BindingFlags.NonPublic);
            Check(inputType != null, "research tile needs a right-button route independent of ContextClickEvent");
            var input = Activator.CreateInstance(inputType!, nonPublic: true);
            void Down(ResearchNode node, int button = 1) =>
                inputType!.GetMethod("Down", instance)!.Invoke(input, new object[] { node, button, 0 });
            void Up(ResearchNode node, int button = 1, int pointer = 0, bool dragging = false) =>
                inputType!.GetMethod("Up", instance)!.Invoke(input, new object[] { node, button, pointer, dragging });
            try
            {
                current.SetValue(null, sim);
                config.SetValue(null, difficulty);
                Check(ActionFor(a) == "Hidden", "hide suppression outside Sandbox");
                Down(a);
                Up(a);
                Check(ReferenceEquals(Placement(), source), "standard games must use the original blueprint");
                Set(difficulty, "<Sandbox>k__BackingField", GameDifficultyConfig.SandboxSetting.Enabled);
                Check(ActionFor(null) == "Hidden" && ActionFor(a) == "Suppress", "show Suppress only for a selection");
                Check(ReferenceEquals(Placement(), source), "a standard game right-click cannot activate simulation later");
                Set(a, "<State>k__BackingField", ResearchNodeState.InProgress);
                Check(ActionFor(a) == "Hidden", "no suppression for research in progress");
                Down(a);
                Up(a);
                Check(ReferenceEquals(Placement(), source), "leave active research to the vanilla right-click handler");
                Set(a, "<State>k__BackingField", ResearchNodeState.Researched);
                Down(a, 0);
                Up(a, 0);
                Check(ActionFor(a) == "Suppress", "left click only selects the technology");
                Down(a);
                Up(b);
                Check(ActionFor(a) == "Suppress" && ActionFor(b) == "Suppress", "release on a different node");
                Down(a);
                Up(a, dragging: true);
                Check(ActionFor(a) == "Suppress", "panning the tree must not suppress research");
                Down(a);
                Up(a, pointer: 1);
                Check(ActionFor(a) == "Suppress", "ignore a different pointer");
                Down(a);
                Up(a, button: 0);
                Check(ActionFor(a) == "Suppress", "a left-button release cannot finish a right click");
                Down(a);
                Up(a);
                Check(ActionFor(a) == "Restore", "a right-button press and release suppresses research");
                Up(a);
                Check(ActionFor(a) == "Restore", "a second release cannot repeat the click");
                Down(a);
                Up(a);
                Check(ActionFor(a) == "Suppress", "right-click restores a suppressed technology");
                Down(a);
                Up(a);
                Check(ActionFor(a) == "Restore" && ActionFor(both) == "Prerequisite" && ActionFor(either) == "Suppress",
                    "distinguish direct suppression, missing prerequisites and alternate paths");
                Down(both);
                Up(both);
                Check(ActionFor(both) == "Prerequisite", "a dependent cannot bypass its suppressed parent");
                var copy = Placement();
                Check(copy.Count == 2 && copy[0].Prototype.Value == low &&
                      copy[1].Prototype.Value == unique, "cascade, multi-tier downgrade and alternate prerequisite");
                var optional = StaticEntityMassPlacer.ApplyConfigMode.ApplyIfNotDisabled;
                Check(Blueprint(true, optional) && !Blueprint(false, optional) && !Blueprint(true, optional, true) &&
                    !Blueprint(true, StaticEntityMassPlacer.ApplyConfigMode.AlwaysApply), "only blueprint and folder history is simulated");
                Set(sim, "m_blueprintPlacer", placer);
                Check(!CanSwitch(mid, placer) && CanSwitch(low, placer) && CanSwitch(mid, Empty<StaticEntityMassPlacer>()),
                    "block suppressed tiers only on the blueprint cursor");
                Check(PlacementLocks(Click(Empty<StaticEntityMassPlacer>(), false)) == null &&
                    PlacementLocks(Click(placer, true)) == null, "leave world copies and ordinary configured defaults alone");
                var bare = Click(placer, false);
                Check(PlacementLocks(bare)!.Contains(recipe), "keep restrictions when copying without settings");
                Check(Defaults() == null && Defaults(lowB)!.Single() == lowA && Defaults(lowA, lowB)!.Count == 0,
                    "bare paste auto-selects only a single remaining recipe");
                Set(low, "<UseAllRecipesAtStartOrAfterUnlock>k__BackingField", true);
                Set(low, "m_recipes", new Lyst<RecipeProto> { lowA, lowB, recipe });
                Check(Defaults(recipe)!.SequenceEqual(new[] { lowA, lowB }), "bare paste of an auto-all machine");
                Set(low, "m_recipes", new Lyst<RecipeProto> { lowA, lowB });
                Set(low, "<UseAllRecipesAtStartOrAfterUnlock>k__BackingField", false);
                var assigned = copy[0].Recipes!.Value;
                Check(assigned.Length == 2 && assigned[0] == lowB && assigned[1] == lowA,
                    $"downgrade tier-specific recipes in blueprint order, dropping only unmatched recipes (got {assigned.Length})");
                Toggle(stageBResearch);
                assigned = Placement()[0].Recipes!.Value;
                Check(assigned.Length == 1 && assigned[0] == lowA, "skip a suppressed destination recipe");
                Toggle(stageBResearch);
                Set(highB, "<IsUnlocked>k__BackingField", false);
                Set(lowA, "<IsUnlocked>k__BackingField", false);
                assigned = Placement()[0].Recipes!.Value;
                Check(assigned.Length == 1 && assigned[0] == lowB, "use locked source hints but skip locked destinations");
                Set(highB, "<IsUnlocked>k__BackingField", true);
                Set(lowA, "<IsUnlocked>k__BackingField", true);
                Check(copy[0].AssignedProducts!.Value.Length == 1 &&
                      copy[0].AssignedProducts!.Value[0] == shared, "retain a shared product");
                Check(copy[0].GetProductAssignedToDepotModule().IsNone &&
                      copy[0].GetProductsToNotify()!.Value.Length == 1, "filter locked cargo and sorter products");
                var fuel = copy[1].GetOptionProtoArray<ProductProto>("AssignedFuel", true)!.Value;
                Check(fuel.Length == 2 && fuel[0].IsNone && fuel[1].Value == shared, "preserve train fuel slots");
                Toggle(restrictions);
                var filtered = Placement()[1];
                var crops = filtered.GetCropSchedule()!.Value;
                Check(crops.Length == 4 && crops[0].Value == potato && crops[1].IsNone && crops[2].IsNone &&
                    crops[3].Value == potato, "clear suppressed crops without shifting rotation slots");
                var groups = filtered.GetProtoArray<VehicleGroupProto>("AllowedTruckGroups", true)!.Value;
                Check(groups.Length == 1 && groups[0] == pickups, "drop locked truck groups");
                Check(filtered.GetInt("ComputingBoostStep") == 0, "disable the office boost without computing");
                Toggle(noRotation);
                Check(!Placement()[1].GetCropSchedule().HasValue, "skip the saved schedule without crop rotation");
                var farmBatch = Click(placer, true);
                var deferred = new BatchCreateStaticEntitiesCmd(ImmutableArray.Create(farmBatch.ConfigData[1]), applyConfiguration: true);
                Toggle(noRotation);
                Toggle(restrictions);
                Check(settingsItem.GetCropSchedule()!.Value[1].Value == corn &&
                    settingsItem.GetProtoArray<VehicleGroupProto>("AllowedTruckGroups", true)!.Value.Length == 2 &&
                    settingsItem.GetInt("ComputingBoostStep") == 2 &&
                    settingsItem.GetOptionProtoArray<ProductProto>("AssignedFuel", true)!.Value[0].Value == exclusive,
                    "simulation must never change stored settings");
                Toggle(b);
                copy = Placement();
                Check(copy.Count == 1 && copy[0].AssignedProducts!.Value.Length == 0,
                    "omit a machine with no available tier when both prerequisites are disabled");
                Node("NewGrant", shared);
                Set(research, "<AllNodes>k__BackingField", completed.ToImmutableArray());
                simulation.GetMethod("RefreshResearch", statics)!.Invoke(null, new object?[] { null });
                Check(Placement()[0].AssignedProducts!.Value[0] == shared, "new research restores shared unlocks");
                Toggle(a);
                Check(Placement()[0].Prototype.Value == mid, "restoring one parent preserves independent restrictions");
                simulation.GetMethod("Reset", instance)!.Invoke(sim, null);
                Check(ActionFor(b) == "Suppress" && ActionFor(both) == "Suppress", "reset clears both kinds of badge");
                Check(CanSwitch(mid, placer), "reset restores cursor tier options");
                Check(PlacementLocks(deferred)!.Contains(rotation) && !PlacementLocks(bare)!.Contains(rotation) &&
                    PlacementLocks(bare)!.Contains(recipe) && PlacementLocks(Click(placer, false)) == null,
                    "deferred and split batches retain their own restrictions after restore");
                Check(ReferenceEquals(Placement(), source) && item.Prototype.Value == high && item.Recipes!.Value.Length == 3 &&
                      item.Recipes.Value[0] == highB && item.Recipes.Value[1] == recipe && item.Recipes.Value[2] == highA &&
                      item.AssignedProducts!.Value.Length == 2 && item.GetProductAssignedToDepotModule().Value == exclusive &&
                      completed.All(n => n.State == ResearchNodeState.Researched) &&
                      unlocked.All(p => p.IsUnlocked), "reset and simulation leave original data intact");
                Toggle(a);
                simulation.GetMethod("Dispose", statics)!.Invoke(null, null);
                Check(ReferenceEquals(Placement(), source), "world teardown clears simulation");
            }
            finally
            {
                current.SetValue(null, null);
                config.SetValue(null, previous);
            }
            Console.WriteLine("PASS: Sandbox research, right-click gestures, downgrades, recipes, farms, trucks, computing, fuel, tier switches and deferred placement defaults.");
        }
    }
}
