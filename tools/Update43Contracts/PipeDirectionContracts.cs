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

        var belts = type.GetMethod("MarkLooseBelts", BindingFlags.Static | BindingFlags.NonPublic)!;
        var belt = new Color32[size * size];
        for (int i = 0; i < 6; i++)
        {
            int start = (i * size + 3) / 6;
            for (int x = 0; x < 170; x++)
            {
                for (int y = 410; y <= 434; y++)
                    if (x >= 23 && x <= 147) belt[y * size + start + x].b = 240;
                if ((x + 29) % 32 < 16) belt[657 * size + start + x].r = 220;
                for (int y = 639; y <= 675; y++)
                    if (x < 32 || x > 138 || y <= 640 || y >= 674 || x == 66)
                        belt[y * size + start + x].g = 255;
            }
        }
        belts.Invoke(null, new object[] { belt, true });
        for (int i = 0; i < 6; i++)
        {
            int start = (i * size + 3) / 6;
            Color32 At(int x, int y) => belt[y * size + start + x];
            Check(At(65, 187).r == 32 && At(65, 172).r == 0 && At(65, 202).r == 0,
                "T1 black tip faces forward");
            Check(At(28, 191).r == 0 && At(140, 205).r == 0, "T1 steel has no copied arrow fragments");
            Check(At(157, 422).b == 240 && At(158, 422).b == 0 &&
                  At(142, 412).b == 240 && At(143, 412).b == 0, "T2 tip advances 15 pixels over 10 rows");
            Check(At(145, 422).b == 240 && At(145, 412).b == 0 && At(145, 432).b == 0 &&
                  At(30, 422).b == 0 && At(30, 412).b == 240, "T2 blue tip and tail face forward");
            for (int y = 640; y <= 674; y++)
            {
                Check(At(17, y).g == 255 && At(152, y).g == 255, "T3 outer frame preserved");
                for (int x = 18; x <= 151; x++)
                {
                    bool border = y == 640 || y == 674 || x < 21 || x > 148;
                    if (At(x, y).g != 0 || (border && At(x, y).r != 0))
                        throw new InvalidOperationException($"T3 stripe residue at {i}, {x}, {y}");
                }
            }
            Check(At(78, 639).g == 255 && At(78, 675).g == 255, "T3 upper and lower frame preserved");
            Check(At(78, 657).r == 220 && At(78, 642).r == 0 && At(78, 672).r == 0 &&
                  At(16, 657).r == 220 && At(78, 674).r == 0, "T3 stripes bend inside the frame");
        }
        Console.WriteLine("Loose belt directions passed for all tiers and six panels.");

        static byte Mark(int tier, int x) =>
            x >= 23 && x < 23 + 44 * tier && (x - 23) % 44 < 18 ? (byte)255 : (byte)0;
    }
}
