using System.Windows;
using System.Windows.Controls;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App;

/// <summary>
/// Report a Bug and Request a Feature. The user writes the text, can add the log (bug only), sees the exact text
/// that will be sent, and must click Send. Nothing is sent before that.
/// </summary>
public static class ReportDialog
{
    public static async Task ShowAsync(Window owner, bool bug)
    {
        var box = new TextBox
        {
            AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 110, MaxHeight = 220, Width = 500,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Tag = bug ? "What happened? What did you click just before?" : "What should Lag Ranger do? Why would it help you?",
        };
        var addLog = new CheckBox
        {
            Content = new TextBlock { Text = "Add the last lines of the log (no names, no addresses)" },
            Margin = new Thickness(0, 12, 0, 0), Width = 500,
            ToolTip = "The log lists what Lag Ranger did and every error. Your user name, PC name and home network addresses are removed. You see the full text below before you send.",
            Visibility = bug ? Visibility.Visible : Visibility.Collapsed,
        };
        var preview = new TextBox
        {
            IsReadOnly = true, TextWrapping = TextWrapping.Wrap, MinHeight = 70, MaxHeight = 200, Width = 500,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, FontSize = 12,
            Foreground = (System.Windows.Media.Brush)Application.Current.Resources["SoftBrush"],
        };
        string Text() => bug
            ? Reports.BugText(box.Text, AppInfo.Version, AppInfo.Windows, addLog.IsChecked == true ? Log.LastLines(Reports.MaxLogLines) : null)
            : box.Text.Trim() + $"\n\nLag Ranger {AppInfo.Version}";
        void Update() => preview.Text = Text();
        box.TextChanged += (_, _) => Update();
        addLog.Checked += (_, _) => Update();
        addLog.Unchecked += (_, _) => Update();
        Update();

        var panel = new StackPanel();
        panel.Children.Add(box);
        panel.Children.Add(addLog);
        panel.Children.Add(new TextBlock { Text = "This exact text will be sent:", Margin = new Thickness(0, 14, 0, 6), FontSize = 13,
            Foreground = (System.Windows.Media.Brush)Application.Current.Resources["SoftBrush"] });
        panel.Children.Add(preview);

        var title = bug ? "Report a Bug" : "Request a Feature";
        var message = bug
            ? "Tell us what went wrong. The text goes to the Lag Ranger mailbox only when you click Send."
            : "Tell us your idea. The text goes to the Lag Ranger mailbox only when you click Send.";
        while (true)
        {
            if (LagDialog.Show(owner, title, message, new[] { "Send", "Cancel" }, panel) != DialogChoice.First) return;
            if (box.Text.Trim().Length < 10)
            {
                LagDialog.Info(owner, title, "Please write a little more (at least 10 letters).");
                continue;
            }
            try
            {
                var text = Text();
                if (bug) await Relay.SendBugAsync(Reports.Subject(box.Text), text);
                else await Relay.SendIdeaAsync(Reports.Subject(box.Text), text);
                LagDialog.Info(owner, "Sent", "Thank you! Your message arrived in the Lag Ranger mailbox.");
                return;
            }
            catch (RelayException ex)
            {
                LagDialog.Info(owner, "Not sent", ex.Message); // the text stays; the dialog opens again
            }
        }
    }
}
