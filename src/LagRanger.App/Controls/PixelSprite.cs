using System.Windows;
using System.Windows.Media;

namespace LagRanger.App.Controls;

/// <summary>Draws one art frame at a whole-number scale, so the pixels stay crisp.</summary>
public sealed class PixelSprite : FrameworkElement
{
    public static readonly DependencyProperty ScaleProperty = DependencyProperty.Register(
        nameof(Scale), typeof(int), typeof(PixelSprite),
        new FrameworkPropertyMetadata(3, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FrameProperty = DependencyProperty.Register(
        nameof(Frame), typeof(string), typeof(PixelSprite),
        new FrameworkPropertyMetadata("nigel", FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public int Scale { get => (int)GetValue(ScaleProperty); set => SetValue(ScaleProperty, value); }
    public string Frame { get => (string)GetValue(FrameProperty); set => SetValue(FrameProperty, value); }

    public PixelSprite()
    {
        SnapsToDevicePixels = true;
        RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
    }

    protected override Size MeasureOverride(Size available)
    {
        var size = PixelArt.SizeOf(Frame);
        return new Size(size.Width * Scale, size.Height * Scale);
    }

    protected override void OnRender(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(Scale, Scale));
        dc.DrawDrawing(PixelArt.Drawing(Frame));
        dc.Pop();
    }
}
