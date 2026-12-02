using System.Globalization;
using System.Windows;
using System.Windows.Media;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Controls;

/// <summary>
/// The Lag Watch graph: the ping of every second, left (start) to right (now). Many seconds share one column on a
/// long watch; a column shows the highest ping in it, so short spikes stay visible. Lost pings are red bars at the
/// top. The dashed line is the spike line: pings above it count as lag spikes.
/// </summary>
public sealed class LagGraph : FrameworkElement
{
    private LagWatchLog? _log;
    private const double LeftAxis = 56, BottomAxis = 24, TopPad = 8;

    public LagGraph()
    {
        Height = 220;
        Loaded += (_, _) => Theme.Changed += InvalidateVisual;
        Unloaded += (_, _) => Theme.Changed -= InvalidateVisual;
    }

    public void Show(LagWatchLog? log)
    {
        _log = log;
        InvalidateVisual();
    }

    private Brush B(string key) => (Brush)(TryFindResource(key) ?? Brushes.Gray);

    protected override void OnRender(DrawingContext dc)
    {
        var w = ActualWidth;
        var h = ActualHeight;
        if (w < LeftAxis + 40 || h < 60) return;
        var plot = new Rect(LeftAxis, TopPad, w - LeftAxis - 4, h - TopPad - BottomAxis);
        var soft = B("SoftBrush");
        var grid = new Pen(B("LineBrush"), 1);
        var typeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        FormattedText Label(string text) => new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 12, soft, dpi);

        var samples = _log?.Samples ?? Array.Empty<WatchSample>();
        var values = samples.Select(s => _log!.Main(s)).ToList();
        var spikeLine = _log?.SpikeLine ?? LagWatchLog.SpikeMinMs;
        var top = Math.Max(spikeLine * 1.3, values.Where(v => v.HasValue).Select(v => v!.Value).DefaultIfEmpty(0).Max() * 1.1);
        top = NiceTop(top);

        // Grid lines and the ms labels on the left
        foreach (var f in new[] { 0.0, 0.5, 1.0 })
        {
            var y = plot.Bottom - f * plot.Height;
            dc.DrawLine(grid, new Point(plot.Left, y), new Point(plot.Right, y));
            var label = Label($"{top * f:0} ms");
            dc.DrawText(label, new Point(plot.Left - 8 - label.Width, y - label.Height / 2));
        }

        if (samples.Count == 0)
        {
            var empty = Label("Click Start Watching. The graph fills in, one dot per second.");
            dc.DrawText(empty, new Point(plot.Left + (plot.Width - empty.Width) / 2, plot.Top + plot.Height / 2 - empty.Height));
            return;
        }

        // Time labels: start and now
        var start = Label(samples[0].Time.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
        var end = Label(samples[^1].Time.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
        dc.DrawText(start, new Point(plot.Left, plot.Bottom + 4));
        dc.DrawText(end, new Point(plot.Right - end.Width, plot.Bottom + 4));

        // The spike line (dashed)
        var spikeY = plot.Bottom - spikeLine / top * plot.Height;
        var dash = new Pen(B("FairBrush"), 1.5) { DashStyle = new DashStyle(new double[] { 4, 4 }, 0) };
        dc.DrawLine(dash, new Point(plot.Left, spikeY), new Point(plot.Right, spikeY));

        // One column per 2 px; each column shows the highest ping of its seconds.
        var columns = Math.Max(1, (int)(plot.Width / 2));
        var perColumn = Math.Max(1.0, values.Count / (double)columns);
        var used = (int)Math.Ceiling(values.Count / perColumn);
        var step = plot.Width / Math.Max(used - 1, 1);
        if (values.Count < columns) step = Math.Min(step, plot.Width / Math.Max(values.Count - 1, 1));
        var line = new StreamGeometry();
        var lost = new List<double>();
        var spikes = new List<Point>();
        using (var g = line.Open())
        {
            var started = false;
            for (var c = 0; c < used; c++)
            {
                var from = (int)(c * perColumn);
                var to = Math.Min(values.Count, (int)((c + 1) * perColumn));
                if (to <= from) to = from + 1;
                var x = plot.Left + c * step;
                double? highest = null;
                var anyLost = false;
                for (var k = from; k < to && k < values.Count; k++)
                {
                    if (values[k] is { } v) highest = highest is null ? v : Math.Max(highest.Value, v);
                    else anyLost = true;
                }
                if (anyLost) lost.Add(x);
                if (highest is not { } max) { started = false; continue; }
                var y = plot.Bottom - Math.Min(max, top) / top * plot.Height;
                if (max > spikeLine) spikes.Add(new Point(x, y));
                if (!started) { g.BeginFigure(new Point(x, y), false, false); started = true; }
                else g.LineTo(new Point(x, y), true, true);
            }
        }
        line.Freeze();
        dc.DrawGeometry(null, new Pen(B("SkyBrush"), 2) { LineJoin = PenLineJoin.Round }, line);

        var bad = B("BadBrush");
        foreach (var p in spikes) dc.DrawEllipse(bad, null, p, 3.5, 3.5);
        foreach (var x in lost) dc.DrawRectangle(bad, null, new Rect(x - 1.5, plot.Top, 3, 10));
    }

    /// <summary>A round top for the scale: 50, 100, 150, 200, 300, 400, 500, 1000 ...</summary>
    private static double NiceTop(double value)
    {
        foreach (var t in new double[] { 50, 100, 150, 200, 300, 400, 500, 750, 1000, 1500, 2000 })
            if (value <= t) return t;
        return Math.Ceiling(value / 1000) * 1000;
    }
}
