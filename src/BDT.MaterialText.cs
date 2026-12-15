// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
using Mafi.Localization;

namespace CoIDesignerToolkit;

internal static partial class BdtLocalization
{
    public static readonly LocStr MaterialIndicator =
        Loc.Str("DesignerToolkit.MaterialsMaterialIndicator", "Show material deliveries and pickups", "Construction material indicator.");
    public static readonly LocStr MaterialIndicatorDescription =
        Loc.Str("DesignerToolkit.MaterialsMaterialIndicatorDescription", "Show assigned deliveries and pickups below the progress bar. Hover over the strip for quantities by material.", "Construction material indicator.");
    public static readonly LocStr Deliveries =
        Loc.Str("DesignerToolkit.MaterialsDeliveries", "Incoming materials", "Construction material indicator.");
    public static readonly LocStr Pickups =
        Loc.Str("DesignerToolkit.MaterialsPickups", "Material pickups", "Construction material indicator.");
    public static readonly LocStr AssignedTrucks =
        Loc.Str("DesignerToolkit.MaterialsAssignedTrucks", "Assigned trucks", "Construction material indicator.");
    public static readonly LocStr Material =
        Loc.Str("DesignerToolkit.MaterialsMaterial", "Material", "Construction material indicator.");
    public static readonly LocStr Delivered =
        Loc.Str("DesignerToolkit.MaterialsDelivered", "Delivered", "Construction material indicator.");
    public static readonly LocStr Collected =
        Loc.Str("DesignerToolkit.MaterialsCollected", "Collected", "Construction material indicator.");
    public static readonly LocStr Incoming =
        Loc.Str("DesignerToolkit.MaterialsIncoming", "Incoming", "Construction material indicator.");
    public static readonly LocStr Assigned =
        Loc.Str("DesignerToolkit.MaterialsAssigned", "Assigned", "Construction material indicator.");
    public static readonly LocStr Pending =
        Loc.Str("DesignerToolkit.MaterialsPending", "Pending", "Construction materials still waiting for a truck reservation.");
    public static readonly LocStr Awaiting =
        Loc.Str("DesignerToolkit.MaterialsAwaiting", "Unassigned", "Construction material indicator.");
}
