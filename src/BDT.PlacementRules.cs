// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using Mafi.Unity.InputControl;

namespace CoIDesignerToolkit;

internal static class PlacementRules
{
    internal static int NudgeStep(KbModifiers modifiers) =>
        (modifiers & KbModifiers.Ctrl) != 0 ? DesignerToolkitSettings.NudgeCtrlStep :
        (modifiers & KbModifiers.Shift) != 0 ? DesignerToolkitSettings.NudgeShiftStep : 1;

    internal static int Cardinal(float yaw, int previous)
    {
        float normalized = (yaw % 360 + 360) % 360;
        if (previous >= 0 && System.Math.Abs((normalized - previous * 90 + 540) % 360 - 180) <= 48)
            return previous;
        return ((int)((normalized + 45) / 90)) & 3;
    }

    internal const int Horizontal = 4;
    internal const int Vertical = 2;

    internal struct Votes
    {
        internal int Weight, Connections, Blocked, Matched;
        internal bool Checked;
    }

    // The inside of the magnet is 13 UI units tall. Keep even a single connection
    // visible and leave a gap at the top until the entire preview matches.
    internal static int MagnetFill(int matched, int total)
    {
        if (matched <= 0 || total <= 0) return 0;
        if (matched >= total) return 13;
        return System.Math.Max(2, System.Math.Min(11, (13 * matched + total / 2) / total));
    }

    // One port is useful locally. Structural matches can attract from farther away.
    // Cap the obstruction penalty so a blocked expansion can still find the main factory.
    internal static double Score(Votes v, int dx, int dy, int dz, bool retained)
    {
        int distance = dx * dx + dy * dy;
        int height = System.Math.Abs(dz);
        if (v.Weight <= 0 || System.Math.Abs(dx) > Horizontal || System.Math.Abs(dy) > Horizontal || height > Vertical) return 0;
        if (v.Weight == 2 && v.Connections == 1 && (distance > 2 || height != 0)) return 0;
        double evidence = v.Weight - System.Math.Min(v.Weight * .45, v.Blocked * 1.25);
        double score = evidence / (1 + distance * .035 + height * .32);
        return score * (retained ? 1.12 : 1);
    }

    internal static int Category(bool error, bool overridable, bool needsConfirmation, bool matched)
    {
        if (error && !overridable) return 0;
        if (error || needsConfirmation) return 1;
        return matched ? 2 : -1;
    }
}
