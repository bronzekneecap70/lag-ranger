using System.Windows;
using System.Windows.Media;
using LagRanger.App.Art;

namespace LagRanger.App.Controls;

/// <summary>Turns the art frames into WPF drawings: one geometry per color, one rectangle per run of pixels.</summary>
internal static class PixelArt
{
    private static readonly Dictionary<string, Drawing> Cache = new();
    private static readonly Dictionary<char, Brush> Brushes = new();

    public static string[] Rows(string frame) => NigelArt.Frames.TryGetValue(frame, out var rows) ? rows : NigelArt.Frames["nigel"];

    public static Size SizeOf(string frame)
    {
        var rows = Rows(frame);
        return new Size(rows[0].Length, rows.Length);
    }

    /// <summary>The frame at 1 unit per pixel, cached.</summary>
    public static Drawing Drawing(string frame)
    {
        if (Cache.TryGetValue(frame, out var cached)) return cached;
        var rows = Rows(frame);
        var geometries = new Dictionary<char, StreamGeometry>();
        var contexts = new Dictionary<char, StreamGeometryContext>();
        for (var y = 0; y < rows.Length; y++)
        {
            var row = rows[y];
            var x = 0;
            while (x < row.Length)
            {
                var c = row[x];
                if (c == '.') { x++; continue; }
                var run = 1;
                while (x + run < row.Length && row[x + run] == c) run++;
                if (!contexts.TryGetValue(c, out var ctx))
                {
                    var g = new StreamGeometry();
                    geometries[c] = g;
                    contexts[c] = ctx = g.Open();
                }
                ctx.BeginFigure(new Point(x, y), true, true);
                ctx.PolyLineTo(new[] { new Point(x + run, y), new Point(x + run, y + 1), new Point(x, y + 1) }, false, false);
                x += run;
            }
        }
        var group = new DrawingGroup();
        foreach (var (c, ctx) in contexts)
        {
            ctx.Close();
            geometries[c].Freeze();
            group.Children.Add(new GeometryDrawing(BrushFor(c), null, geometries[c]));
        }
        RenderOptions.SetEdgeMode(group, EdgeMode.Aliased);
        group.Freeze();
        return Cache[frame] = group;
    }

    private static Brush BrushFor(char c)
    {
        if (Brushes.TryGetValue(c, out var b)) return b;
        var rgb = NigelArt.Colors[c];
        var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
        brush.Freeze();
        return Brushes[c] = brush;
    }
}
