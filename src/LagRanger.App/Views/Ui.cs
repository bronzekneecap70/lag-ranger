using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LagRanger.Core;

namespace LagRanger.App.Views;

/// <summary>Small building blocks shared by the pages: result rows, tags and info marks.</summary>
internal static class Ui
{
    public static Brush Res(string key) => (Brush)Application.Current.Resources[key];

    public static ContentControl InfoMark(string help) => new()
    {
        Style = (Style)Application.Current.Resources["InfoMark"],
        ToolTip = help,
    };

    /// <summary>A status tag (BONZER / DODGY / CROOK / HOGGING) with its hover text.</summary>
    public static Border Tag(string text, Level level, string help)
    {
        var (fg, bg) = level switch
        {
            Level.Good => ("GoodBrush", "GoodTagBrush"),
            Level.Fair => ("FairBrush", "FairTagBrush"),
            _ => ("BadBrush", "BadTagBrush"),
        };
        var tag = new Border
        {
            Style = (Style)Application.Current.Resources["Tag"],
            ToolTip = help,
            Child = new TextBlock { Text = text, FontSize = 12, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.NoWrap },
        };
        tag.SetResourceReference(Border.BorderBrushProperty, fg);
        tag.SetResourceReference(Border.BackgroundProperty, bg);
        ((TextBlock)tag.Child).SetResourceReference(TextBlock.ForegroundProperty, fg);
        return tag;
    }

    /// <summary>One row: colored square, name, (i) mark, value, and a tag on the right.</summary>
    public static Grid Row(string name, string? help, string value, UIElement? tag, bool square = true)
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star), MinWidth = 140 });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 90 });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        // Square, then the name with its (i) mark inline, so a long name wraps instead of running into the value.
        var left = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
        if (square)
        {
            var box = new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Top };
            box.SetResourceReference(Border.BackgroundProperty, "SkyBrush");
            box.Margin = new Thickness(0, 5, 12, 0);
            DockPanel.SetDock(box, Dock.Left);
            left.Children.Add(box);
        }
        var nameText = new TextBlock { FontSize = 16, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        nameText.Inlines.Add(new System.Windows.Documents.Run(name));
        if (help is not null)
            nameText.Inlines.Add(new System.Windows.Documents.InlineUIContainer(InfoMark(help)) { BaselineAlignment = BaselineAlignment.Center });
        left.Children.Add(nameText);
        grid.Children.Add(left);

        var val = new TextBlock { Text = value, FontSize = 16, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0) };
        val.SetResourceReference(TextBlock.ForegroundProperty, "SoftBrush");
        Grid.SetColumn(val, 1);
        grid.Children.Add(val);

        if (tag is not null)
        {
            Grid.SetColumn(tag, 2);
            grid.Children.Add(tag);
        }
        return grid;
    }

    public static Grid ResultRow(ResultLine line) =>
        Row(line.Name, Rating.Help(line.Kind), line.Text, Tag(line.Tag, line.Level, Rating.TagHelp(line.Level)));
}
