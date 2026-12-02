namespace LagRanger.Core;

/// <summary>
/// What Network Nigel says. He is an Aussie koala ranger: first person ("I"), relaxed, friendly slang,
/// and he does not like stingrays. The program shows every line in capital letters in his speech bubble.
/// </summary>
public static class NigelLines
{
    public static readonly IReadOnlyList<string> Catchphrases = new[]
    {
        "G'day! Your ping's gone walkabout, mate. Let's go find it.",
        "G'day, mate! Ready when you are. Hit Run Check.",
    };

    public static readonly IReadOnlyList<string> Idle = new[]
    {
        "Strewth, it's quiet out here. Good time for a check, mate.",
        "I hug my router like a gum tree. Best signal in the bush.",
        "Lag is like a stingray. You never see it coming. I hate stingrays.",
        "Cable beats Wi-Fi, mate. Every arvo, every time.",
        "A good ping is under 40 ms. Anything more and I get twitchy.",
        "No worries. Your secrets stay on this PC. I only send pings.",
        "Packet loss? Not on my watch, mate.",
        "I've seen faster dial-up in a dunny. Kidding. Probably.",
        "Fair dinkum, a microwave can mess with 2.4 GHz Wi-Fi.",
        "Thick walls eat Wi-Fi for brekkie. Move closer to the router.",
        "If a game lags, close the big downloads first. Easy as.",
        "Jitter is when your ping can't sit still. Like me near a stingray.",
        "My binoculars spot slow apps from a mile off.",
        "Crikey, that router's got more lights than a Christmas tree.",
        "Rebooting the router fixes more than you'd think, mate.",
        "Cloud backup in the middle of a match? Strewth.",
        "Your ISP is the bloke past the router. Sometimes he's crook.",
        "Ping is a round trip. Like a boomerang, but faster.",
        "I'm not lazy. Koalas just save their bandwidth.",
        "Rule one in the bush: never trust a stingray or open Wi-Fi.",
        "Wi-Fi 5 GHz is quick but short. 2.4 GHz goes far but slow.",
        "A speed test uses a bit of data. I always ask first.",
        "She'll be right, mate. Probably just the Wi-Fi.",
        "Click me if you're bored. I don't bite. Drop bears do.",
        "Low ping, no stingrays. That's the dream.",
    };

    /// <summary>Lines while the jeep chase runs (one new line each run, owner pick).</summary>
    public static readonly IReadOnlyList<string> Chase = new[]
    {
        "Strewth! These roos want my bandwidth!",
        "Crikey! Testing your ping... no worries!",
        "Hold on to your hat, mate! Pinging the router!",
        "Faster, mate! The big red one's catching up!",
        "Roos behind, packets ahead! Nearly there!",
        "Counting your packets... and the roos. Too many roos!",
        "I've outrun worse. Well, a stingray once. Barely.",
        "Hang on, mate! Measuring your speed at full throttle!",
    };

    public static readonly IReadOnlyList<string> Clicked = new[]
    {
        "Oi! Easy on the fur, mate.",
        "Careful, I bruise like a gum leaf.",
        "That tickles! Run a check, would ya?",
        "No stingrays on you, right? Good.",
    };

    public static string ForResult(CheckResult r) => r.Place switch
    {
        ProblemPlace.NoNetwork => "Crikey, we're cut off from the world, mate!",
        ProblemPlace.NoInternet => "The router's home, but the internet's gone walkabout!",
        ProblemPlace.RouterSilent => "Your router's playing possum, mate.",
        ProblemPlace.HomeNetwork => "Found the culprit, mate! It's hiding close to home.",
        ProblemPlace.Internet => "Your home's bonzer. The trouble's further down the track.",
        ProblemPlace.LoadOnly => "Quiet line's fine, but fill it up and the lag piles in like roos at a waterhole!",
        ProblemPlace.PingBlocked => "Pings can't get through here, mate. Speed's still measured fair and square.",
        ProblemPlace.SpeedOnly => "Speed's a bit sluggish, mate. Let's sort it out.",
        _ when r.SpeedFailed => "The speed server's gone quiet on us, mate. Give it another go in a minute.",
        _ => "Bonzer! Your connection's fit as a mallee bull!",
    };

    public static string ForHog(string app) => $"Crikey! {app}'s hogging the pipe, mate!";

    public static string ForChase(Random random, string? last) => Pick(Chase, random, last);

    public static string ForIdle(Random random, string? last) => Pick(Idle, random, last);

    /// <summary>Holiday sayings (first person). The first line of each holiday is the one in the approved spec.</summary>
    public static IReadOnlyList<string> ForHoliday(Holiday holiday) => holiday switch
    {
        Holiday.Halloween => new[]
        {
            "Watch out for drop bears, mate. Oh wait...",
            "Drop bears are real. I should know. Boo!",
            "The scariest thing tonight? 300 ms ping.",
            "Trick or treat? I'll take a low ping, ta.",
        },
        Holiday.Christmas => new[]
        {
            "Merry Christmas! It's 35 degrees, mate!",
            "Santa's sleigh runs on cable. Wi-Fi drops out over the ocean.",
            "Best present? Zero packet loss. Bonzer!",
            "Prawns on the barbie and a ping under 40. Perfect Christmas.",
        },
        Holiday.NewYear => new[]
        {
            "Happy New Year from the harbour, mate!",
            "New year's resolution: less lag, more fun.",
            "Counting down from 10. Your ping should count lower.",
            "Fireworks are bonzer. Firework lag spikes are not.",
        },
        Holiday.Valentine => new[]
        {
            "Love ya more than fast Wi-Fi, mate.",
            "Roses are red, routers blink green. Best ping you've seen.",
            "My heart beats for low latency.",
            "Be my valentine? I'll share my bandwidth.",
        },
        Holiday.StPatrick => new[]
        {
            "Top o' the arvo to ya!",
            "Found a pot of gold. It was a gigabit cable.",
            "Green means go. Green lights on the router mean go too.",
            "Lucky ping today, mate. Let's check it.",
        },
        Holiday.Easter => new[]
        {
            "The Easter Bilby's here, mate!",
            "I hid the best ping in your router. Go find it.",
            "Bilbies don't do Wi-Fi. They dig tunnels. Like cables.",
            "Chocolate egg for you, low ping for me. Fair deal.",
        },
        Holiday.July4 => new[]
        {
            "This how you do it, mate? Yeehaw?",
            "Happy Fourth! Fireworks out there, packets in here.",
            "I put on the hat. Do I get a hot dog now?",
            "Freedom from lag spikes. Even I can salute that.",
        },
        Holiday.Thanksgiving => new[]
        {
            "Eucalyptus pie. You're welcome, mate.",
            "I'm thankful for low ping and no stingrays.",
            "Too much turkey? Your download should be stuffed, not your router.",
            "Pass the gum leaves. And the gravy, I suppose.",
        },
        _ => Array.Empty<string>(),
    };

    private static string Pick(IReadOnlyList<string> lines, Random random, string? last)
    {
        if (lines.Count == 1) return lines[0];
        string line;
        do line = lines[random.Next(lines.Count)]; while (line == last);
        return line;
    }
}
