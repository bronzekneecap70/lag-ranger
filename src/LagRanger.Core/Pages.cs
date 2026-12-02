namespace LagRanger.Core;

/// <summary>The tabs of the program, in sidebar order. The names follow the title case rule (a test checks it).</summary>
public enum PageId { RunCheck, LagWatch, WhatUsesMyInternet, GameServers, MyConnection, FixProblems }

public static class Pages
{
    public static readonly IReadOnlyList<PageId> All = new[] { PageId.RunCheck, PageId.LagWatch, PageId.WhatUsesMyInternet, PageId.GameServers, PageId.MyConnection, PageId.FixProblems };

    public static string Title(PageId page) => page switch
    {
        PageId.RunCheck => "Run Check",
        PageId.LagWatch => "Lag Watch",
        PageId.GameServers => "Game Server Ping",
        PageId.WhatUsesMyInternet => "What Uses My Internet",
        PageId.MyConnection => "Wi-Fi or Cable",
        PageId.FixProblems => "Fix Common Problems",
        _ => page.ToString(),
    };

    /// <summary>The one short line under the page title.</summary>
    public static string Line(PageId page) => page switch
    {
        PageId.RunCheck => "Check your ping, packet loss and speed. Tick the tests you want.",
        PageId.LagWatch => "Catch lag that comes and goes: a ping every second until you stop.",
        PageId.GameServers => "Find the game server region with the lowest lag for you.",
        PageId.WhatUsesMyInternet => "The programs that use your internet right now.",
        PageId.MyConnection => "How your PC connects to your router.",
        PageId.FixProblems => "Pick your problem to see the steps, easiest first.",
        _ => "",
    };

    /// <summary>The hover text of the tab.</summary>
    public static string Help(PageId page) => page switch
    {
        PageId.RunCheck => "Measure ping, packet loss, jitter and speed, and find out where a problem starts.",
        PageId.LagWatch => "Ping once a second for minutes or hours, and see when lag spikes happen and where they start.",
        PageId.GameServers => "Measure the lag to the cloud regions where many online games run their servers.",
        PageId.WhatUsesMyInternet => "See which programs use the internet now, so you can close the ones that slow your game down.",
        PageId.MyConnection => "See if you use Wi-Fi or a cable, how strong the Wi-Fi signal is, and the speed to your router.",
        PageId.FixProblems => "Step-by-step fixes for lag, slow internet, Wi-Fi drops, broken calls and more.",
        _ => "",
    };
}
