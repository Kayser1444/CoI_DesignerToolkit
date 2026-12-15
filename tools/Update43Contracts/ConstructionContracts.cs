using System.Reflection;
using System.Runtime.CompilerServices;
using Mafi;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Economy;
using Mafi.Core.Entities.Static;
using Mafi.Core.Products;
using Mafi.Core.Vehicles;
using Mafi.Core.Vehicles.Jobs;
using Mafi.Core.Vehicles.Trucks;

public static partial class Program
{
    private static void ConstructionContracts(string mod)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = Assembly.LoadFrom(mod).GetType("CoIDesignerToolkit.ConstructionMaterials", true)!;
        var view = RuntimeHelpers.GetUninitializedObject(type);
        var field = type.GetField("m_next", flags)!;
        var rows = (System.Collections.IList)Activator.CreateInstance(field.FieldType)!;
        var trucks = new HashSet<int>();
        Set(view, "m_next", rows);
        Set(view, "m_trucks", trucks);
        var registry = DispatchProxy.Create<IVehicleBuffersRegistry, ReservationProxy>();
        var reservations = (ReservationProxy)(object)registry;
        var native = Blank<VehicleBuffersRegistry>();
        var inputs = new Mafi.Collections.Dict<IProductBuffer, RegisteredInputBuffer>();
        var outputs = new Mafi.Collections.Dict<IProductBuffer, RegisteredOutputBuffer>();
        Set(native, "m_registeredInputBuffers", inputs);
        Set(native, "m_registeredOutputBuffers", outputs);
        var bind = type.GetMethod("SetRegistry", BindingFlags.Static | BindingFlags.Public)!;
        var steel = Product("Steel");
        var parts = Product("ConstructionParts2");
        var truck = Blank<Truck>();
        Set(truck, "m_id", new EntityId(401));
        var delivery = Blank<CargoDeliveryJob>();
        Set(delivery, "m_id", new VehicleJobId(402));
        Set(delivery, "m_truck", truck);
        var pickup = Blank<CargoPickUpJob>();
        Set(pickup, "m_id", new VehicleJobId(403));
        Set(pickup, "m_vehicleForCargoJob", truck);

        void Site(ProductProto product, int total, int present, int pending, bool removing = false, bool exact = false)
        {
            var buffer = new ProductBuffer(total.Quantity(), product);
            buffer.StoreExactly(present.Quantity());
            var site = Blank<EntityConstructionProgress>();
            Set(site, "<TotalCost>k__BackingField", new AssetValue(product, total.Quantity()));
            Set(site, "<AlreadyRemovedCost>k__BackingField", AssetValue.Empty);
            Set(site, "<IsDeconstruction>k__BackingField", removing);
            Set(site, "<Buffers>k__BackingField", ImmutableArray.Create<IProductBufferReadOnly>(buffer));
            var jobs = new VehicleJobs();
            if (pending > 0) jobs.TryAddJob(removing ? pickup : delivery);
            object wrapper = removing ? reservations.Output = Blank<RegisteredOutputBuffer>() :
                reservations.Input = Blank<RegisteredInputBuffer>();
            Set(wrapper, "Buffer", buffer);
            Set(wrapper, "m_pendingQuantity", pending.Quantity());
            Set(wrapper, "m_jobs", jobs);
            if (exact)
            {
                if (removing) outputs.Add(buffer, reservations.Output!);
                else inputs.Add(buffer, reservations.Input!);
            }
            type.GetMethod("AddSite", flags)!.Invoke(view, new object[] { site, exact ? native : registry });
        }

        static T Blank<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
        int Open(int index, bool removing) => (int)rows[index]!.GetType()
            .GetMethod("Open")!.Invoke(rows[index], new object[] { removing })!;

        void CheckSpan(bool removing, int left, int width, int total)
        {
            var span = ((Percent left, Percent width))type
                .GetMethod("ReservationSpan", BindingFlags.Static | BindingFlags.NonPublic)!
                .Invoke(null, new object[] { rows, removing })!;
            Check(span.left == Percent.FromRatio(left, total) && span.width == Percent.FromRatio(width, total),
                $"reservation strip expected offset {left}/{total} and width {width}/{total}");
        }

        CheckSpan(false, 0, 0, 1);
        Site(parts, 50, 0, 50);
        CheckSpan(false, 0, 50, 50);
        rows.Clear();
        trucks.Clear();
        Site(parts, 60, 30, 20);
        Site(parts, 40, 0, 20);
        Site(steel, 2, 0, 0);
        Check(rows.Count == 2 && Open(0, false) == 30 && Open(1, false) == 2, "mixed materials aggregate by product");
        CheckSpan(false, 30, 40, 102);
        Check(trucks.SetEquals(new[] { 401 }), "one assigned truck across two sections");
        rows.Clear();
        trucks.Clear();
        Site(parts, 60, 20, 10, true);
        Site(parts, 40, 10, 20, true);
        Check(Open(0, true) == 10 && trucks.Count == 1, "pickups deduplicate and clamp to each section");
        CheckSpan(true, 10, 20, 100);
        rows.Clear();
        trucks.Clear();
        Site(parts, 60, 30, 0);
        Check(Open(0, false) == 30 && trucks.Count == 0, "canceled assignment leaves unassigned materials");
        CheckSpan(false, 30, 0, 60);
        rows.Clear();
        bind.Invoke(null, new object[] { native });
        try
        {
            Site(parts, 60, 30, 20, exact: true);
            Site(steel, 50, 20, 15, removing: true, exact: true);
            Check(Open(0, false) == 10 && Open(1, true) == 5, "native indexes use the construction buffer directly");
        }
        finally { bind.Invoke(null, new object?[] { null }); }
        Console.WriteLine("PASS: grouped reservations, mixed products, cancellations and unique delivery/pickup trucks.");
    }

    public class ReservationProxy : DispatchProxy
    {
        public RegisteredInputBuffer? Input;
        public RegisteredOutputBuffer? Output;
        protected override object? Invoke(MethodInfo? method, object?[]? args) => method?.Name switch
        {
            "TryGetInputBuffer" => (Option<RegisteredInputBuffer>)Input!,
            "TryGetOutputBuffer" => (Option<RegisteredOutputBuffer>)Output!,
            _ => throw new NotSupportedException(method?.Name)
        };
    }
}
