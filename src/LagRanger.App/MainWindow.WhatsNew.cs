using System.Windows;
using System.Windows.Controls;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App;

/// <summary>Family rule 24: after every update, a "What's New" pop-up lists the changes in plain words.</summary>
public partial class MainWindow
{
    /// <summary>Shows the pop-up once after an update. A first start or an older version shows nothing.</summary>
    private void ShowWhatsNewAfterUpdate()
    {
        var last = Settings.Current.LastVersion;
        var current = AppInfo.Version;
        if (string.Equals(last, current, StringComparison.Ordinal)) return;
        // Lag Ranger ran here before (an update) when the updater started it, or when it left settings or past checks.
        var ranBefore = ProgramUpdate.JustUpdated || last is not null || Settings.FileExisted || PastChecks.List.Count > 0;
        Settings.Current.LastVersion = current;
        Settings.Save();
        if (!ranBefore) return;
        if (last is not null && !ReleaseInfo.IsNewer(current, last)) return; // an older copy was started again
        var notes = WhatsNew.Since(last, current);
        if (notes.Count == 0) return;
        Log.Info("update", $"What's New shown ({last ?? "earlier version"} to {current})");
        WhatsNewDialog(notes).ShowDialog();
    }

    private LagDialog WhatsNewDialog(IReadOnlyList<(string Version, IReadOnlyList<string> Lines)> notes) =>
        LagDialog.Create(this, $"What's New in Version {AppInfo.Version}",
            "Lag Ranger was updated. This is what changed:", new[] { "OK" }, WhatsNewList(notes));

    /// <summary>One block per version (newest first), one bullet per change.</summary>
    private static StackPanel WhatsNewList(IReadOnlyList<(string Version, IReadOnlyList<string> Lines)> notes)
    {
        var panel = new StackPanel { MaxWidth = 520 };
        foreach (var (version, lines) in notes)
        {
            if (notes.Count > 1)
                panel.Children.Add(new TextBlock
                {
                    Text = $"Version {version}", FontWeight = FontWeights.Bold, FontSize = 15,
                    Margin = new Thickness(0, panel.Children.Count == 0 ? 0 : 10, 0, 4),
                });
            foreach (var line in lines)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var dot = new TextBlock { Text = "•", FontSize = 15, Margin = new Thickness(0, 0, 8, 0) };
                dot.SetResourceReference(TextBlock.ForegroundProperty, "SkyBrush");
                var text = new TextBlock { Text = line, FontSize = 15, TextWrapping = TextWrapping.Wrap };
                Grid.SetColumn(text, 1);
                row.Children.Add(dot);
                row.Children.Add(text);
                panel.Children.Add(row);
            }
        }
        return panel;
    }
}
