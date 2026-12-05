using System.Windows;
using System.Windows.Controls;
using LagRanger.App.Services;

namespace LagRanger.App;

public enum DialogChoice { None, First, Second, Third }

/// <summary>Lag Ranger's own message box: themed, title bar in the page color, buttons in a wrap panel.</summary>
public partial class LagDialog : Window
{
    private DialogChoice _choice = DialogChoice.None;

    public LagDialog()
    {
        InitializeComponent();
        Theme.Attach(this);
        Closed += (_, _) => Extra.Content = null; // the extra part can be shown again in a new dialog
    }

    /// <summary>Shows the dialog. The first button is the main one; the last one also closes with Esc.</summary>
    public static DialogChoice Show(Window? owner, string title, string message, IReadOnlyList<string> buttons, UIElement? extra = null, int cancelIndex = -1)
    {
        var dialog = Create(owner, title, message, buttons, extra, cancelIndex);
        dialog.ShowDialog();
        return dialog._choice;
    }

    /// <summary>Builds the dialog without showing it (the screenshot run shows it without waiting for a click).</summary>
    public static LagDialog Create(Window? owner, string title, string message, IReadOnlyList<string> buttons, UIElement? extra = null, int cancelIndex = -1)
    {
        var dialog = new LagDialog();
        if (owner is { IsLoaded: true }) dialog.Owner = owner;
        else dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        dialog.TitleText.Text = title;
        dialog.MessageText.Text = message;
        if (extra is not null) dialog.Extra.Content = extra;
        for (var i = 0; i < buttons.Count; i++)
        {
            var choice = (DialogChoice)(i + 1);
            var button = new Button
            {
                Content = buttons[i],
                Style = (Style)Application.Current.Resources[i == 0 ? "PrimaryButton" : "BaseButton"],
                IsDefault = i == 0,
                IsCancel = i == (cancelIndex >= 0 ? cancelIndex : buttons.Count - 1),
                Margin = new Thickness(10, 0, 0, 8),
            };
            button.Click += (_, _) => { dialog._choice = choice; dialog.Close(); };
            dialog.Buttons.Children.Add(button);
        }
        return dialog;
    }

    public static void Info(Window? owner, string title, string message) => Show(owner, title, message, new[] { "OK" });
}
