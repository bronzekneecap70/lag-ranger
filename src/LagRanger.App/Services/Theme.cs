using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace LagRanger.App.Services;

/// <summary>
/// Light ("Outback noon") and dark ("Southern Cross") colors. Every brush is used as a DynamicResource, so
/// the program changes color at once. "Same as Windows" follows the Windows app mode, which Lag Ranger only
/// reads. The title bar of every window gets the page color too (family rule).
/// </summary>
public static class Theme
{
    private static readonly Dictionary<string, string> Dark = new()
    {
        ["BgBrush"] = "#0E161D", ["SidebarBrush"] = "#111C25", ["CardBrush"] = "#17232D", ["InputBrush"] = "#1D2C38",
        ["HoverBrush"] = "#243747", ["LineBrush"] = "#2A3B4A", ["TextBrush"] = "#EAF6FF", ["SoftBrush"] = "#9DB4C6",
        ["SkyBrush"] = "#4FB8FF", ["SkyHoverBrush"] = "#7BCBFF", ["OnSkyBrush"] = "#06121C", ["LimeBrush"] = "#A6E22E",
        ["GoodBrush"] = "#A6E22E", ["FairBrush"] = "#FFD84D", ["BadBrush"] = "#FF6B6B",
        ["GoodTagBrush"] = "#1F3315", ["FairTagBrush"] = "#3A3416", ["BadTagBrush"] = "#3D1E22",
        ["BubbleBrush"] = "#F2FAFF", ["InkBrush"] = "#0E2A3D",
    };

    private static readonly Dictionary<string, string> Light = new()
    {
        ["BgBrush"] = "#E9F4FB", ["SidebarBrush"] = "#DDEEF8", ["CardBrush"] = "#FFFFFF", ["InputBrush"] = "#F1F8FD",
        ["HoverBrush"] = "#D3E7F4", ["LineBrush"] = "#BCD7EA", ["TextBrush"] = "#0E2A3D", ["SoftBrush"] = "#4B6A80",
        ["SkyBrush"] = "#1E7FC2", ["SkyHoverBrush"] = "#2C8FD6", ["OnSkyBrush"] = "#FFFFFF", ["LimeBrush"] = "#4F8A10",
        ["GoodBrush"] = "#3F7A0C", ["FairBrush"] = "#8A6D08", ["BadBrush"] = "#C0392B",
        ["GoodTagBrush"] = "#EAF5DC", ["FairTagBrush"] = "#FBF3D5", ["BadTagBrush"] = "#FBE3E0",
        ["BubbleBrush"] = "#FFFFFF", ["InkBrush"] = "#0E2A3D",
    };

    public static event Action? Changed;

    public static bool IsLight { get; private set; }

    public static void Start()
    {
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category == UserPreferenceCategory.General && Settings.Current.Theme == ThemeChoice.Windows)
                Application.Current?.Dispatcher.BeginInvoke(Apply);
        };
        Apply();
    }

    public static void Set(ThemeChoice choice)
    {
        Settings.Current.Theme = choice;
        Settings.Save();
        Apply();
    }

    /// <summary>Same as Windows, then Dark, then Light.</summary>
    public static void Next() => Set(Settings.Current.Theme switch
    {
        ThemeChoice.Windows => ThemeChoice.Dark,
        ThemeChoice.Dark => ThemeChoice.Light,
        _ => ThemeChoice.Windows,
    });

    public static string ChoiceText => Settings.Current.Theme switch
    {
        ThemeChoice.Dark => "Theme: Dark",
        ThemeChoice.Light => "Theme: Light",
        _ => "Theme: Same as Windows",
    };

    private static void Apply()
    {
        IsLight = Settings.Current.Theme switch
        {
            ThemeChoice.Light => true,
            ThemeChoice.Dark => false,
            _ => WindowsUsesLightApps(),
        };
        var resources = Application.Current.Resources;
        foreach (var (key, hex) in IsLight ? Light : Dark)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            resources[key] = brush;
        }
        foreach (Window window in Application.Current.Windows) ApplyTitleBar(window);
        Changed?.Invoke();
    }

    public static Color Color(string key) => ((SolidColorBrush)Application.Current.Resources[key]).Color;

    /// <summary>Reads (only reads) "Choose your default app mode". Missing = dark.</summary>
    private static bool WindowsUsesLightApps()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value != 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException)
        {
            return false;
        }
    }

    /// <summary>Call from every window: the title bar takes the page color (Windows 11; Windows 10 gets dark or light).</summary>
    public static void Attach(Window window)
    {
        window.SourceInitialized += (_, _) => ApplyTitleBar(window);
    }

    private static void ApplyTitleBar(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return;
        var bg = Color("BgBrush");
        var text = Color("TextBrush");
        var dark = IsLight ? 0 : 1;
        var caption = bg.R | (bg.G << 8) | (bg.B << 16);
        var textColor = text.R | (text.G << 8) | (text.B << 16);
        // 20 = immersive dark mode, 35 = caption color, 36 = caption text color. Older Windows ignore the codes.
        DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
        DwmSetWindowAttribute(handle, 35, ref caption, sizeof(int));
        DwmSetWindowAttribute(handle, 36, ref textColor, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
