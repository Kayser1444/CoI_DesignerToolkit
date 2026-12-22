// CoI Designer Toolkit
// Copyright (c) 2026 Kayser1444
// Licensed under the MIT License.
using System.Reflection;
using UnityEngine;

public static partial class Program
{
    private static void PipeDirectionContracts(string mod)
    {
        var type = Assembly.LoadFrom(mod).GetType("CoIDesignerToolkit.PipeDirections", true)!;
        var remap = type.GetMethod("RemapBands", BindingFlags.Static | BindingFlags.NonPublic)!;
        const int size = 1024, pitch = size / 4;
        var bands = new[] { (.010, .16365), (.17365, .37807), (.38807, .64354), (.010, .34223) };
        foreach (bool large in new[] { false, true })
        {
            // Synthetic groups with unequal leading/trailing space catch
            // mirrored arrows, wrong tier selection and stray side decoration.
            var pixels = new Color32[size * size];
            var tiers = large ? new[] { 4 } : new[] { 1, 2, 3 };
            foreach (int tier in tiers)
            {
                var (bottom, end) = bands[tier - 1];
                int middle = (int)((bottom + end) * .5 * size);
                for (int y = (int)(bottom * size); y < end * size; y++)
                    for (int x = 0; x < size; x++)
                        pixels[y * size + x].b = Math.Abs(y - middle) <= 5
                            ? Mark(tier, x % (pitch * 2)) : (byte)71;
            }
            pixels[^1].b = 91;
            remap.Invoke(null, new object[] { pixels, large, true });
            Check(pixels[^1].b == 91, "Non-pipe islands are untouched");
            foreach (int tier in tiers)
            {
                var (bottom, end) = bands[tier - 1];
                for (int face = 0; face <= 4; face++)
                {
                    int y = (int)((bottom + face * (end - bottom) / 4) * size);
                    int shift = face % 2 * pitch / 2;
                    for (int x = 0; x < size; x++)
                        if (pixels[y * size + x].b != Mark(tier, (x + shift) % pitch))
                            throw new InvalidOperationException($"Pipe {tier}, face {face}, x={x}");
                }
            }

            // Do not reinterpret a different texture layout as vanilla artwork.
            Array.Clear(pixels);
            try
            {
                remap.Invoke(null, new object[] { pixels, large, true });
                throw new InvalidOperationException("Mismatched pipe mask was accepted");
            }
            catch (TargetInvocationException ex) when (ex.InnerException is InvalidOperationException) { }
        }
        Console.WriteLine("Pipe directions passed for all tiers, both sides, crown and underside seam.");

        static byte Mark(int tier, int x) =>
            x >= 23 && x < 23 + 44 * tier && (x - 23) % 44 < 18 ? (byte)255 : (byte)0;
    }
}
