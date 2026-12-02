using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using LagRanger.Core;

namespace LagRanger.App.Views;

/// <summary>
/// Fix Common Problems: one card per problem. A card shows the problem and its usual cause; a click opens the
/// steps, easiest first. Only one card is open at a time, so the page stays short.
/// </summary>
public partial class FixView : UserControl
{
    private readonly List<(Button Header, StackPanel Steps, TextBlock Arrow)> _cards = new();

    /// <summary>A step button was clicked (the main window opens the page or starts the check).</summary>
    public event Action<FixAction>? FixRequested;

    public FixView()
    {
        InitializeComponent();
        TitleText.Text = Pages.Title(PageId.FixProblems);
        LineText.Text = Pages.Line(PageId.FixProblems);
        TitleInfo.ToolTip = "Step-by-step fixes for the internet problems people meet most, easiest first. " +
                            "Lag Ranger changes nothing itself: a button only opens a page or starts a check.";
        foreach (var problem in CommonProblems.All) Problems.Children.Add(Card(problem));
    }

    private Border Card(CommonProblem problem)
    {
        var card = new Border { Margin = new Thickness(0, 0, 0, 12), Padding = new Thickness(0) };
        card.SetResourceReference(StyleProperty, "Card");

        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var titles = new StackPanel();
        titles.Children.Add(new TextBlock { Text = problem.Title, FontSize = 17, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        var cause = new TextBlock { Text = problem.Cause, FontSize = 14, Margin = new Thickness(0, 2, 0, 0), TextWrapping = TextWrapping.Wrap };
        cause.SetResourceReference(TextBlock.ForegroundProperty, "SoftBrush");
        titles.Children.Add(cause);
        head.Children.Add(titles);
        var arrow = new TextBlock
        {
            Text = "", FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"), FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0),
        };
        arrow.SetResourceReference(TextBlock.ForegroundProperty, "SkyBrush");
        Grid.SetColumn(arrow, 1);
        head.Children.Add(arrow);

        var header = new Button
        {
            Content = head, HorizontalContentAlignment = HorizontalAlignment.Stretch, HorizontalAlignment = HorizontalAlignment.Stretch,
            Padding = new Thickness(22, 16, 22, 16), ToolTip = "Show the steps to fix this.",
        };
        header.SetResourceReference(StyleProperty, "CardHeaderButton");

        var steps = new StackPanel { Margin = new Thickness(22, 0, 22, 16), Visibility = Visibility.Collapsed };
        for (var i = 0; i < problem.Steps.Count; i++) steps.Children.Add(StepRow(i + 1, problem.Steps[i]));

        var entry = (header, steps, arrow);
        _cards.Add(entry);
        header.Click += (_, _) => Toggle(entry);

        var body = new StackPanel();
        body.Children.Add(header);
        body.Children.Add(steps);
        card.Child = body;
        return card;
    }

    private void Toggle((Button Header, StackPanel Steps, TextBlock Arrow) card)
    {
        var open = card.Steps.Visibility != Visibility.Visible;
        foreach (var c in _cards)
        {
            c.Steps.Visibility = Visibility.Collapsed;
            c.Arrow.Text = "";
            c.Header.ToolTip = "Show the steps to fix this.";
        }
        if (!open) return;
        card.Steps.Visibility = Visibility.Visible;
        card.Arrow.Text = "";
        card.Header.ToolTip = "Hide the steps.";
    }

    /// <summary>Opens one problem (screenshot run).</summary>
    public void Open(int index) => Toggle(_cards[index]);

    private Grid StepRow(int number, HowToStep step)
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var badge = new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Top };
        badge.SetResourceReference(Border.BackgroundProperty, "SkyBrush");
        var digit = new TextBlock { Text = number.ToString(), FontWeight = FontWeights.Bold, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        digit.SetResourceReference(TextBlock.ForegroundProperty, "OnSkyBrush");
        badge.Child = digit;
        grid.Children.Add(badge);

        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = step.Text, FontSize = 15, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
        if (step.Action != FixAction.None && new Fix("", "", "", "", step.Action).ActionText is { } text)
        {
            var button = new Button { Content = text, Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            button.SetResourceReference(StyleProperty, "LimeButton");
            button.Click += (_, _) => FixRequested?.Invoke(step.Action);
            var wrap = new WrapPanel();
            wrap.Children.Add(button);
            body.Children.Add(wrap);
        }
        Grid.SetColumn(body, 1);
        grid.Children.Add(body);
        return grid;
    }
}
