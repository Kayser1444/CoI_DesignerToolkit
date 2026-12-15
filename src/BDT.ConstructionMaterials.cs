// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
using System;
using System.Collections.Generic;
using System.Reflection;
using CoI.AutoHelpers.Logging;
using HarmonyLib;
using Mafi;
using Mafi.Core.Entities.Static;
using Mafi.Core.Products;
using Mafi.Core.Syncers;
using Mafi.Core.Vehicles;
using Mafi.Core.Vehicles.Jobs;
using Mafi.Core.Vehicles.Trucks;
using Mafi.Localization;
using Mafi.Unity.Ui.Inspectors;
using Mafi.Unity.Ui.Library;
using Mafi.Unity.Ui.Library.Inspectors;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;
using Mafi.Unity.UiToolkit.Library.FloatingPanel;
using L = CoIDesignerToolkit.BdtLocalization;

namespace CoIDesignerToolkit;

/// <summary>One read-only view per inspector. Only the active construction UI samples reservations.</summary>
internal sealed class ConstructionMaterials
{
    private static readonly ModLogger s_log = new("BDT.Materials");
    private static IVehicleBuffersRegistry? s_registry;
    private static readonly FieldInfo? s_pickups = AccessTools.Field(typeof(RegisteredOutputBuffer), "m_jobs");
    private static readonly PropertyInfo? s_allJobs = AccessTools.Property(typeof(VehicleJobs), "AllJobs");
    private static readonly FieldInfo? s_pickupVehicle = AccessTools.Field(typeof(CargoPickUpJob), "m_vehicleForCargoJob");
    private static readonly FieldInfo? s_deliveryTruck = AccessTools.Field(typeof(CargoDeliveryJob), "m_truck");

    public static void Install(Harmony harmony) =>
        harmony.Patch(AccessTools.Constructor(typeof(ConstructionUi)), postfix:
            new HarmonyMethod(typeof(ConstructionMaterials), nameof(Attach)));

    // An upgrade can require the same product the building normally consumes. Look up
    // the actual construction buffer directly when available. The public entity/product
    // lookup returns the first match and is safe only after an identity check.
    private static Mafi.Collections.Dict<IProductBuffer, RegisteredInputBuffer>? s_inputs;
    private static Mafi.Collections.Dict<IProductBuffer, RegisteredOutputBuffer>? s_outputs;

    public static void SetRegistry(IVehicleBuffersRegistry? registry)
    {
        s_registry = registry;
        s_inputs = null;
        s_outputs = null;
        if (registry is not VehicleBuffersRegistry native) return;
        s_inputs = AccessTools.Field(typeof(VehicleBuffersRegistry), "m_registeredInputBuffers")?.GetValue(native)
            as Mafi.Collections.Dict<IProductBuffer, RegisteredInputBuffer>;
        s_outputs = AccessTools.Field(typeof(VehicleBuffersRegistry), "m_registeredOutputBuffers")?.GetValue(native)
            as Mafi.Collections.Dict<IProductBuffer, RegisteredOutputBuffer>;
    }

    private static void Attach(ConstructionUi __instance)
    {
        for (int i = 0; i < __instance.ChildrenCount; i++)
        {
            if (__instance[i] is not ProgressBar) continue;
            var view = new ConstructionMaterials();
            __instance.InsertAt(i + 1, view.m_line);
            // The line may be hidden. Its parent must drive the next refresh.
            __instance.DoOnSyncPeriodically(() => view.Refresh(__instance.Progress));
            break;
        }
    }

    // Cancel ConstructionUi's bottom margin only while the strip is visible.
    private readonly Row m_line = new Row().AlignSelfStretch().Padding(1.px()).Height(7.px())
        .MarginTop(-1.pt()).TranslateY(-1.px()).MarginBottom(1.pt()).Class(Cls.displayBgCompact).Hide();
    private readonly Row m_reservation = new Row().AlignSelfStretch().Height(80.Percent()).IgnoreInputPicking();
    private readonly List<Material> m_rows = new();
    private readonly List<Material> m_next = new();
    private readonly HashSet<int> m_trucks = new();
    private bool m_removing, m_failed;
    private int m_count, m_revision;

    private ConstructionMaterials()
    {
        m_line.Add(m_reservation, new UiComponent().Class(Cls.displayGlass).Opacity(0.6f).IgnoreInputPicking());
        m_line.Floater(() =>
        {
            var body = new Column(3.px()).Padding(4.pt()).AlignItemsStretch();
            body.Observe(() => m_revision).Do(_ => FillTooltip(body));
            return body;
        });
    }

    private struct Material
    {
        public ProductProto Product;
        public int Total, Present, Assigned;
        public int Open(bool removing) => (removing ? Present : Total - Present) - Assigned;
    }

    private void Refresh(IConstructionProgress? progress)
    {
        if (m_failed) return;
        try
        {
            if (!DesignerToolkitSettings.MaterialIndicator || s_registry == null ||
                progress is not IEntityConstructionProgress local)
            {
                m_line.Hide();
                return;
            }

            m_next.Clear();
            m_trucks.Clear();
            if (local is GroupedConstructionProgressForUi group)
            {
                // Group buffers are synthetic and have no reservations. Query each real section.
                var state = GroupedConstructionProgressForUi.GetConstructionState(group.Entities, out bool conflict);
                if (!conflict)
                    foreach (var entity in group.Entities)
                        if (!entity.IsDestroyed && entity.ConstructionState == state &&
                            entity.ConstructionProgress.ValueOrNull is { } member)
                            AddSite(member, s_registry);
            }
            else if (!local.Entity.IsDestroyed)
                AddSite(local, s_registry);

            bool removing = local.IsDeconstruction;
            bool pending = false;
            bool changed = removing != m_removing || m_next.Count != m_rows.Count || m_count != m_trucks.Count;
            for (int i = 0; i < m_next.Count; i++)
            {
                Material row = m_next[i];
                pending |= removing ? row.Present > 0 : row.Present < row.Total;
                if (!changed)
                {
                    Material old = m_rows[i];
                    changed = old.Product != row.Product || old.Total != row.Total ||
                              old.Present != row.Present || old.Assigned != row.Assigned;
                }
            }

            m_line.Visible(pending);
            if (!changed) return;
            m_removing = removing;
            m_count = m_trucks.Count;
            m_rows.Clear();
            m_rows.AddRange(m_next);
            m_revision++;
            Draw();
        }
        catch (Exception ex)
        {
            m_failed = true;
            m_line.Hide();
            s_log.Exception(ex, "Construction material indicator disabled for this inspector");
        }
    }

    private void AddSite(IEntityConstructionProgress site, IVehicleBuffersRegistry registry)
    {
        foreach (var buffer in site.Buffers)
        {
            var product = buffer.Product;
            int total = site.TotalCost.GetQuantityOf(product).Value - site.AlreadyRemovedCost.GetQuantityOf(product).Value;
            if (total <= 0) continue;
            int present = Math.Min(total, buffer.Quantity.Value);
            int reserved = 0;
            if (site.IsDeconstruction)
            {
                var output = s_outputs != null && buffer is IProductBuffer real && s_outputs.TryGetValue(real, out var match)
                    ? match : registry.TryGetOutputBuffer(site.Entity, product).ValueOrNull;
                if (output != null && ReferenceEquals(output.Buffer, buffer))
                {
                    reserved = Math.Min(present, output.PendingQuantity.Value);
                    if (reserved > 0 && s_pickups?.GetValue(output) is VehicleJobs jobs &&
                        s_allJobs?.GetValue(jobs) is IEnumerable<IVehicleJob> pickups)
                        CountTrucks(pickups);
                }
            }
            else
            {
                var input = s_inputs != null && buffer is IProductBuffer real && s_inputs.TryGetValue(real, out var match)
                    ? match : registry.TryGetInputBuffer(site.Entity, product).ValueOrNull;
                if (input != null && ReferenceEquals(input.Buffer, buffer))
                {
                    reserved = Math.Min(total - present, input.PendingQuantity.Value);
                    if (reserved > 0) CountTrucks(input.AllReservedJobs);
                }
            }
            int index = 0;
            while (index < m_next.Count && m_next[index].Product != product) index++;
            if (index == m_next.Count) m_next.Add(new Material { Product = product });
            Material row = m_next[index];
            row.Total += total;
            row.Present += present;
            row.Assigned += Math.Max(0, reserved);
            m_next[index] = row;
        }
    }

    private void CountTrucks(IEnumerable<IVehicleJob> jobs)
    {
        foreach (var job in jobs)
        {
            Truck? truck = job switch
            {
                CargoDeliveryJob delivery => s_deliveryTruck?.GetValue(delivery) as Truck,
                CargoPickUpJob pickup => s_pickupVehicle?.GetValue(pickup) as Truck,
                MixedCargoDeliveryJob mixed => mixed.Truck,
                _ => null
            };
            if (truck != null) m_trucks.Add(truck.Id.Value);
        }
    }

    // Match storage: incoming reservations extend from the on-site quantity.
    // Pickups occupy the last reserved portion of the materials still on site.
    private static (Percent left, Percent width) ReservationSpan(List<Material> rows, bool removing)
    {
        long total = 0, present = 0, assigned = 0;
        foreach (var row in rows)
        {
            total += row.Total;
            present += row.Present;
            assigned += row.Assigned;
        }
        if (total == 0) return (Percent.Zero, Percent.Zero);
        Percent quantity = Percent.FromRatio(present, total);
        Percent width = Percent.FromRatio(assigned, total).Min(removing ? quantity : quantity.InverseTo100());
        return (removing ? quantity - width : quantity, width);
    }

    private void Draw()
    {
        var (left, width) = ReservationSpan(m_rows, m_removing);
        m_reservation.Background(m_removing
            ? BufferWithSlider.PENDING_REMOVAL_BAR_CLR
            : BufferWithSlider.PENDING_DELIVERY_BAR_CLR);
        m_reservation.Width(width).AbsolutePosition(left: left, nullSkipsClear: true);
        m_reservation.Visible(width.IsPositive);
    }

    private void FillTooltip(Column body)
    {
        body.Clear();
        var title = m_removing ? L.Pickups : L.Deliveries;
        var heading = TooltipRow();
        heading.Add(new Title(title.AsFormatted).NoBorder().PaddingLeft(0.px()).MarginLeft(0.px()).TextLeftMiddle(),
            new Label(L.AssignedTrucks.AsFormatted).TextLeftMiddle().MarginLeft(6.px()),
            new Display(m_count.ToLocCached()).MinDigits(2).AlignTextLeft());
        body.Add(heading);

        var header = TooltipRow();
        header.Add(new Label(L.Material.AsFormatted).TextLeftMiddle().FontBold().FlexGrow(1f));
        header.Add(Cell((m_removing ? L.Collected : L.Delivered).AsFormatted).FontBold());
        header.Add(Cell((m_removing ? L.Assigned : L.Incoming).AsFormatted).FontBold());
        header.Add(Cell((m_removing ? L.Awaiting : L.Pending).AsFormatted).FontBold());
        body.Add(header);
        foreach (var item in m_rows)
        {
            var line = TooltipRow();
            line.Add(new Icon(item.Product, noTooltip: true).Size(24.px()),
                new Label(item.Product.Strings.Name.AsFormatted).TextLeftMiddle().MinWidth(134.px()).FlexGrow(1f));
            line.Add(Cell((m_removing ? item.Total - item.Present : item.Present).ToLocCached()),
                Cell(item.Assigned.ToLocCached()), Cell(item.Open(m_removing).ToLocCached()));
            body.Add(line);
        }

        static Row TooltipRow() => new Row(6.px()).JustifyItemsStart().AlignItemsCenter();
        static Label Cell(LocStrFormatted value) => new Label(value).TextLeftMiddle().Width(96.px());
    }
}
