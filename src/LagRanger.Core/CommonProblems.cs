namespace LagRanger.Core;

/// <summary>One step of a how-to: what to do, and a button when Lag Ranger can open the right page.</summary>
public sealed record HowToStep(string Text, FixAction Action = FixAction.None);

/// <summary>A common internet problem, what usually causes it, and the steps to fix it, easiest first.</summary>
public sealed record CommonProblem(string Id, string Title, string Cause, IReadOnlyList<HowToStep> Steps);

/// <summary>
/// The Fix Common Problems page: plain how-tos for the problems people meet most. Easiest and most likely
/// steps first. Lag Ranger changes nothing itself: a button only opens a page or starts a check.
/// </summary>
public static class CommonProblems
{
    public static readonly IReadOnlyList<CommonProblem> All = new CommonProblem[]
    {
        new("game-lag", "Games lag, stutter or rubber-band",
            "Usually other traffic on your line, Wi-Fi trouble, or a game server far away.",
            new HowToStep[]
            {
                new("Run a check while the game is open. It shows if the problem is inside your home or past your router.", FixAction.RunCheck),
                new("Close or pause downloads, game updates, cloud backup and video streams on this PC.", FixAction.OpenAppsPage),
                new("Ask others at home to pause big downloads or 4K streams while you play."),
                new("Use a network cable instead of Wi-Fi. A cable gives a steady ping; Wi-Fi jumps.", FixAction.OpenConnectionPage),
                new("In the game, pick the server region closest to you."),
                new("Restart your router: unplug it, wait 30 seconds, plug it back in."),
            }),
        new("slow", "The internet is slow",
            "Something else fills the line, the Wi-Fi is weak, or the plan is slower than you think.",
            new HowToStep[]
            {
                new("Run a check with the download and upload speed tests ticked.", FixAction.RunCheck),
                new("See which programs use the internet now, and pause the big ones.", FixAction.OpenAppsPage),
                new("Restart your router: unplug it, wait 30 seconds, plug it back in."),
                new("On Wi-Fi, move closer to the router, or test with a cable to compare.", FixAction.OpenConnectionPage),
                new("Look up the speed of your internet plan on your bill. On Wi-Fi, 50 to 70 % of the plan is normal."),
                new("If a cable test is far below your plan, call your internet provider and tell them your numbers."),
            }),
        new("speed-low", "Speed is lower than my internet plan",
            "Wi-Fi, an old cable or network port, or other devices that use the line at the same time.",
            new HowToStep[]
            {
                new("Test with a network cable plugged straight into the router. Wi-Fi rarely reaches the full plan speed.", FixAction.OpenConnectionPage),
                new("Look at the link speed on the Wi-Fi or Cable page. 100 Mbps there means the cable or port limits you: use a Cat5e or Cat6 cable.", FixAction.OpenConnectionPage),
                new("Pause downloads on all devices at home, then test again.", FixAction.RunCheck),
                new("Restart the router and the modem."),
                new("If a cable test is still far below the plan at different times of day, call your internet provider."),
            }),
        new("calls", "Video calls freeze or voices break up",
            "Usually a weak upload, packet loss, or another program that uploads at the same time.",
            new HowToStep[]
            {
                new("Run a check with ping and upload ticked. Calls need about 3 Mbps up and no packet loss.", FixAction.RunCheck),
                new("Pause cloud backup and photo sync (OneDrive, Google Drive, iCloud) during the call.", FixAction.OpenAppsPage),
                new("Use a cable, or sit closer to the router.", FixAction.OpenConnectionPage),
                new("Turn off your camera for a moment: voice needs much less upload."),
            }),
        new("wifi-drops", "Wi-Fi drops or is weak",
            "Distance, walls, other Wi-Fi networks nearby, or the PC's power saving.",
            new HowToStep[]
            {
                new("See your Wi-Fi signal strength.", FixAction.OpenConnectionPage),
                new("Move closer to the router, or move the router higher and out of cupboards, away from metal and microwaves."),
                new("Use the 5 GHz network if your router has one (it is often named with \"5G\"). It is faster close to the router."),
                new("Restart your router: unplug it, wait 30 seconds, plug it back in."),
                new("Forget the Wi-Fi network on this PC and connect again.", FixAction.OpenWiFiSettings),
                new("For gaming, a network cable is the best fix."),
            }),
        new("evening", "Lag only at certain times, like evenings",
            "Many people in your area use the internet at the same time, or someone at home starts big downloads.",
            new HowToStep[]
            {
                new("Run a check at a good time and at a bad time. Past Checks on the Run Check page shows the difference.", FixAction.RunCheck),
                new("Check what uses the internet at the bad time, on this PC and others at home.", FixAction.OpenAppsPage),
                new("If your home network is fine but the internet is slow every evening, your provider is busy. Tell them the times and numbers."),
            }),
        new("no-internet", "No internet at all",
            "The PC lost the network, the router hangs, or your provider has an outage.",
            new HowToStep[]
            {
                new("Check that Wi-Fi is on, or that the cable is plugged in at both ends.", FixAction.OpenNetworkSettings),
                new("Restart your router and modem: unplug them, wait 30 seconds, plug them back in. Wait 2 minutes."),
                new("Run a check. If your router answers but the internet does not, the problem is at your provider.", FixAction.RunCheck),
                new("Check your provider's website or app on your phone (mobile data) for an outage."),
                new("Restart the PC."),
            }),
    };
}
