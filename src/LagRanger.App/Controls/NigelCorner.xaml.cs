using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Controls;

/// <summary>
/// Nigel in his corner: a small idle bounce, a blink now and then, a new idle saying every 30 to 60 seconds,
/// and a saying when he is clicked. His size follows the family rule: about a quarter of the window height,
/// between 180 and 300 pixels, at the largest whole pixel scale that fits.
/// </summary>
public partial class NigelCorner : UserControl
{
    public const double MinHeightPx = 180, MaxHeightPx = 300;

    private readonly DispatcherTimer _bounce = new() { Interval = TimeSpan.FromMilliseconds(520) };
    private readonly DispatcherTimer _idle = new();
    private readonly DispatcherTimer _blinkEnd = new() { Interval = TimeSpan.FromMilliseconds(160) };
    private readonly Random _random = new();
    private bool _up, _blink;
    private int _ticks;
    private string? _lastIdle;

    public NigelCorner()
    {
        InitializeComponent();
        _bounce.Tick += (_, _) =>
        {
            _up = !_up;
            Bounce.Y = _up ? -Nigel.Scale : 0;
            if (++_ticks % 9 == 0) { _blink = true; UpdateFrame(); _blinkEnd.Start(); }
        };
        _blinkEnd.Tick += (_, _) => { _blinkEnd.Stop(); _blink = false; UpdateFrame(); };
        _idle.Tick += (_, _) => Say(_lastIdle = NextIdle());
        Nigel.MouseLeftButtonUp += (_, e) => { Say(NigelLines.Clicked[_random.Next(NigelLines.Clicked.Count)]); e.Handled = true; };
        HolidayCostume.Changed += UpdateFrame;
        Loaded += (_, _) =>
        {
            UpdateFrame();
            if (SpeechBubble.Animate && SystemParameters.ClientAreaAnimation) _bounce.Start();
            var holiday = HolidayCostume.Current;
            var lines = holiday == Holiday.None ? NigelLines.Catchphrases : NigelLines.ForHoliday(holiday);
            Say(lines[SpeechBubble.Animate ? _random.Next(lines.Count) : 0]);
        };
        Unloaded += (_, _) => { _bounce.Stop(); _idle.Stop(); _blinkEnd.Stop(); };
    }

    /// <summary>Sets Nigel's pixel scale from the window height (family rule 16).</summary>
    public void FitTo(double windowHeight)
    {
        var rows = PixelArt.SizeOf("nigel").Height;
        var target = Math.Clamp(windowHeight / 4, MinHeightPx, MaxHeightPx);
        var scale = Math.Max(1, (int)Math.Floor(target / rows));
        if (scale * rows < MinHeightPx && (scale + 1) * rows <= MaxHeightPx) scale++;
        Nigel.Scale = scale;
        var compact = scale <= 2;
        Bubble.TextWidth = compact ? 190 : 230;
        Bubble.TextSize = compact ? 19 : 21;
        Bubble.TailFromRight = PixelArt.SizeOf("nigel").Width * scale * 0.45;
    }

    public double SpriteWidth => PixelArt.SizeOf("nigel").Width * Nigel.Scale;

    /// <summary>An idle saying. While a costume is on, every third saying is a holiday one.</summary>
    private string NextIdle()
    {
        var holiday = HolidayCostume.Current;
        if (holiday != Holiday.None && _random.Next(3) == 0)
        {
            var lines = NigelLines.ForHoliday(holiday);
            return lines[_random.Next(lines.Count)];
        }
        return NigelLines.ForIdle(_random, _lastIdle);
    }

    public void Say(string line)
    {
        Bubble.Say(line);
        _idle.Stop();
        _idle.Interval = TimeSpan.FromSeconds(_random.Next(30, 61));
        if (SpeechBubble.Animate) _idle.Start();
    }

    private void UpdateFrame() => Nigel.Frame = HolidayCostume.Frame(_blink);
}
