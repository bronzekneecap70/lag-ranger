using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace LagRanger.App.Controls;

/// <summary>
/// Nigel's speech bubble. <see cref="Say"/> pops the bubble in with a few hard steps (8-bit style) and types the
/// text in. The size is reserved first, so the bubble does not jump. With Windows animations off, the text shows at once.
/// </summary>
public partial class SpeechBubble : UserControl
{
    private static readonly double[] PopSteps = { 0.55, 0.85, 1.06, 1.0 };
    private readonly DispatcherTimer _pop = new() { Interval = TimeSpan.FromMilliseconds(45) };
    private readonly DispatcherTimer _type = new() { Interval = TimeSpan.FromMilliseconds(26) };
    private string _text = "";
    private int _shown, _step;

    public SpeechBubble()
    {
        InitializeComponent();
        _pop.Tick += (_, _) =>
        {
            if (++_step >= PopSteps.Length) { _pop.Stop(); _type.Start(); return; }
            Pop.ScaleX = Pop.ScaleY = PopSteps[_step];
        };
        _type.Tick += (_, _) =>
        {
            _shown = Math.Min(_text.Length, _shown + 2);
            Text.Text = _text[.._shown];
            if (_shown >= _text.Length) _type.Stop();
        };
        Unloaded += (_, _) => { _pop.Stop(); _type.Stop(); };
    }

    /// <summary>When false (screenshots), the bubble shows the full text at once.</summary>
    public static bool Animate { get; set; } = true;

    public double TextWidth { get => Text.Width; set => Text.Width = value; }

    public double TextSize { get => Text.FontSize; set { Text.FontSize = value; Text.LineHeight = value + 1; } }

    /// <summary>Where the tail points: distance from the right edge.</summary>
    public double TailFromRight { get => Tail.Margin.Right; set => Tail.Margin = new Thickness(0, -3, value, 0); }

    public string Current => _text;

    public void Say(string line)
    {
        _pop.Stop();
        _type.Stop();
        _text = line.ToUpperInvariant();
        Root.Visibility = Visibility.Visible;
        if (!Animate || !SystemParameters.ClientAreaAnimation)
        {
            Pop.ScaleX = Pop.ScaleY = 1;
            Text.MinHeight = 0;
            Text.Text = _text;
            return;
        }
        Text.Text = _text;
        Text.Measure(new Size(double.IsNaN(Text.Width) ? double.PositiveInfinity : Text.Width, double.PositiveInfinity));
        Text.MinHeight = Text.DesiredSize.Height;
        Text.Text = "";
        _shown = 0;
        _step = 0;
        Pop.ScaleX = Pop.ScaleY = PopSteps[0];
        _pop.Start();
    }

    public void Hide()
    {
        _pop.Stop();
        _type.Stop();
        Root.Visibility = Visibility.Collapsed;
    }
}
