using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using LagRanger.App.Services;

namespace LagRanger.App.Controls;

/// <summary>
/// The "check is running" loop (owner idea): Nigel drives a jeep down an outback road and three kangaroos hop
/// after him. It loops until <see cref="Finish"/>; then the jeep slows down, the kangaroos turn and hop away,
/// and <see cref="Finished"/> fires. Light theme: outback noon. Dark theme: night under the Southern Cross.
/// Everything is drawn in "art pixels" at a whole-number scale, like the sprites.
/// </summary>
public sealed class ChaseScene : FrameworkElement
{
    public const int ArtHeight = 84;
    private const int Ground = 60;
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(80);
    private const int StopTicks = 22;

    private readonly DispatcherTimer _timer = new() { Interval = Tick };
    private int _frame;
    private double _far, _mid, _near;   // scroll positions of hills, trees and road
    private double _speed = 1;
    private int _stopTick = -1;
    private double _rooAway;           // how far the kangaroos have hopped back after the stop

    public event Action? Finished;

    public ChaseScene()
    {
        SnapsToDevicePixels = true;
        RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
        _timer.Tick += (_, _) => Step();
        Unloaded += (_, _) => _timer.Stop();
        Theme.Changed += InvalidateVisual;
    }

    public int Scale => ActualWidth >= 900 ? 3 : 2;

    public bool IsRunning => _timer.IsEnabled;

    public void Start()
    {
        _frame = 0;
        _speed = 1;
        _stopTick = -1;
        _rooAway = 0;
        if (SpeechBubble.Animate) _timer.Start();
        InvalidateVisual();
    }

    /// <summary>Shows one still frame (screenshots and "animations off").</summary>
    public void ShowStill(int frame)
    {
        _timer.Stop();
        _frame = frame;
        _far = frame; _mid = frame * 3; _near = frame * 6;
        InvalidateVisual();
    }

    /// <summary>The check is done: slow down, let the kangaroos hop away, then raise <see cref="Finished"/>.</summary>
    public void Finish()
    {
        if (!_timer.IsEnabled) { Finished?.Invoke(); return; }
        _stopTick = 0;
    }

    public void Stop() => _timer.Stop();

    private void Step()
    {
        _frame++;
        if (_stopTick >= 0)
        {
            _stopTick++;
            _speed = Math.Max(0, 1 - _stopTick / 10.0);
            if (_stopTick > 8) _rooAway += 5;
            if (_stopTick >= StopTicks)
            {
                _timer.Stop();
                Finished?.Invoke();
            }
        }
        _far += 1 * _speed;
        _mid += 3 * _speed;
        _near += 6 * _speed;
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size available) =>
        new(double.IsInfinity(available.Width) ? 600 : available.Width, ArtHeight * (available.Width >= 900 ? 3 : 2));

    protected override void OnRender(DrawingContext dc)
    {
        var scale = Scale;
        var w = Math.Ceiling(ActualWidth / scale);
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight), 10, 10));
        dc.PushTransform(new ScaleTransform(scale, scale));
        var night = !Theme.IsLight;

        DrawSky(dc, w, night);
        DrawHills(dc, w, night);
        // Gum trees on the horizon
        var treeSize = PixelArt.SizeOf("gum_tree");
        for (var x = -Mod(_mid, 110); x < w + 20; x += 110)
            Sprite(dc, "gum_tree", Math.Round(x + 30), Ground - treeSize.Height + 3);

        // Red dirt and the road
        dc.DrawRectangle(Brush(night ? 0x6E3C24 : 0xC46E3E), null, new Rect(0, Ground, w, ArtHeight - Ground));
        dc.DrawRectangle(Brush(night ? 0x8A5636 : 0xD69660), null, new Rect(0, Ground + 4, w, 10));
        for (var x = -Mod(_near, 24); x < w; x += 24)
            dc.DrawRectangle(Brush(night ? 0xB08A62 : 0xF0C896), null, new Rect(Math.Round(x), Ground + 9, 10, 1));
        for (var x = -Mod(_near, 37); x < w; x += 37)
        {
            dc.DrawRectangle(Brush(night ? 0x5A301C : 0xAA5A32), null, new Rect(Math.Round(x), Ground + 18, 1, 1));
            dc.DrawRectangle(Brush(night ? 0x5A301C : 0xAA5A32), null, new Rect(Math.Round(x) + 13, Ground + 2, 1, 1));
        }

        // The jeep with Nigel at the wheel
        var jeepX = Math.Round(w * 0.62);
        var bounce = _speed > 0.2 && _frame % 4 < 2 ? 1 : 0;
        var jeepY = Ground + 10 - 12 - 2 - bounce;
        if (_speed > 0.05)
        {
            for (var k = 0; k < 3; k++)
            {
                var phase = (_frame * 2 + k * 5) % 15;
                var r = 2 + phase / 4;
                dc.DrawEllipse(Brush(night ? 0x9C8468 : 0xE2C4A0), null,
                    new Point(jeepX - 4 - phase * 2, Ground + 9 - phase / 3.0), r, r);
            }
        }
        Sprite(dc, "driver", jeepX + 8, jeepY - 11);
        Sprite(dc, "jeep", jeepX, jeepY);
        var wheel = _speed > 0.05 && (_frame / 2) % 2 == 0 ? "wheel_a" : "wheel_b";
        Sprite(dc, wheel, jeepX + 3, jeepY + 7);
        Sprite(dc, wheel, jeepX + 24, jeepY + 7);

        // Three kangaroos: they chase, and after the stop they turn and hop away
        var rooStart = jeepX - 70;
        var roo = PixelArt.SizeOf("roo_air");
        for (var k = 0; k < 3; k++)
        {
            var phase = (_frame + k * 3) % 8;
            var hop = (int)Math.Round(10 * Math.Sin(Math.PI * phase / 8));
            var frame = hop > 3 ? "roo_air" : "roo_land";
            var x = rooStart - k * 30 + (k % 2) * 4 - _rooAway;
            if (x + roo.Width < 0) continue;
            var y = Ground + 9 - roo.Height - hop;
            Sprite(dc, frame, Math.Round(x), y, mirror: _stopTick > 8);
        }

        dc.Pop();
        dc.Pop();
    }

    private static void DrawSky(DrawingContext dc, double w, bool night)
    {
        int top = night ? 0x0A1A2E : 0x7EC8F5, bottom = night ? 0x173A5A : 0xC8E8FA;
        const int bands = 10;
        for (var i = 0; i < bands; i++)
            dc.DrawRectangle(Brush(Mix(top, bottom, i / (double)(bands - 1))), null,
                new Rect(0, Math.Floor(i * Ground / (double)bands), w, Math.Ceiling(Ground / (double)bands) + 1));
        if (night)
        {
            var star = Brush(0xEAF6FF);
            var dim = Brush(0x7FA6C9);
            // The Southern Cross (four bright stars and a small one), high on the left
            foreach (var (x, y) in new[] { (34, 6), (36, 22), (28, 14), (43, 12) })
                dc.DrawRectangle(star, null, new Rect(x, y, 1, 1));
            dc.DrawRectangle(dim, null, new Rect(39, 16, 1, 1));
            // Small stars spread over the sky (always the same places)
            var seed = 7u;
            for (var i = 0; i < w / 6; i++)
            {
                seed = seed * 1103515245 + 12345;
                var x = (seed >> 8) % (uint)Math.Max(1, w);
                seed = seed * 1103515245 + 12345;
                var y = (seed >> 8) % (Ground - 14);
                if (x is > 24 and < 48 && y < 26) continue;
                dc.DrawRectangle(dim, null, new Rect(x, y, 1, 1));
            }
            // Moon
            dc.DrawEllipse(Brush(0xE8EEF2), null, new Point(w - 30, 14), 6, 6);
            dc.DrawEllipse(Brush(top), null, new Point(w - 27, 12), 5, 5);
        }
        else
        {
            dc.DrawEllipse(Brush(0xFFE278), null, new Point(w - 30, 14), 8, 8);
        }
    }

    private void DrawHills(DrawingContext dc, double w, bool night)
    {
        var off = Mod(_far, 200);
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            for (var bx = -off; bx < w; bx += 200)
            {
                ctx.BeginFigure(new Point(bx, Ground), true, true);
                ctx.PolyLineTo(new[]
                {
                    new Point(bx + 30, Ground - 12), new Point(bx + 70, Ground - 6), new Point(bx + 110, Ground - 15),
                    new Point(bx + 160, Ground - 5), new Point(bx + 200, Ground),
                }, true, false);
            }
        }
        g.Freeze();
        dc.DrawGeometry(Brush(night ? 0x3A2A2E : 0xD68452), null, g);
    }

    private static void Sprite(DrawingContext dc, string frame, double x, double y, bool mirror = false)
    {
        var size = PixelArt.SizeOf(frame);
        dc.PushTransform(mirror
            ? new MatrixTransform(-1, 0, 0, 1, x + size.Width, y)
            : new TranslateTransform(x, y));
        dc.DrawDrawing(PixelArt.Drawing(frame));
        dc.Pop();
    }

    private static double Mod(double v, double m) => ((v % m) + m) % m;

    private static int Mix(int a, int b, double t)
    {
        int Ch(int shift) => (int)Math.Round(((a >> shift) & 0xFF) * (1 - t) + ((b >> shift) & 0xFF) * t);
        return (Ch(16) << 16) | (Ch(8) << 8) | Ch(0);
    }

    private static readonly Dictionary<int, Brush> Brushes = new();

    private static Brush Brush(int rgb)
    {
        if (Brushes.TryGetValue(rgb, out var b)) return b;
        var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
        brush.Freeze();
        return Brushes[rgb] = brush;
    }
}
