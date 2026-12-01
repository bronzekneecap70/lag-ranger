namespace LagRanger.Core;

/// <summary>The tabs of the program, in sidebar order. The names follow the title case rule (a test checks it).</summary>
public enum PageId { RunCheck, WhatUsesMyInternet, MyConnection }

public static class Pages
{
    public static readonly IReadOnlyList<PageId> All = new[] { PageId.RunCheck, PageId.WhatUsesMyInternet, PageId.MyConnection };

    public static string Title(PageId page) => page switch
    {
        PageId.RunCheck => "Run Check",
        PageId.WhatUsesMyInternet => "What Uses My Internet",
        PageId.MyConnection => "Wi-Fi or Cable",
        _ => page.ToString(),
    };

    /// <summary>The one short line under the page title.</summary>
    public static string Line(PageId page) => page switch
    {
        PageId.RunCheck => "Check your ping, packet loss and speed in about 30 seconds.",
        PageId.WhatUsesMyInternet => "The programs that use your internet right now.",
        PageId.MyConnection => "How your PC connects to your router.",
        _ => "",
    };

    /// <summary>The hover text of the tab.</summary>
    public static string Help(PageId page) => page switch
    {
        PageId.RunCheck => "Measure ping, packet loss, jitter and speed, and find out where a problem starts.",
        PageId.WhatUsesMyInternet => "See which programs use the internet now, so you can close the ones that slow your game down.",
        PageId.MyConnection => "See if you use Wi-Fi or a cable, how strong the Wi-Fi signal is, and the speed to your router.",
        _ => "",
    };
}
