using LagRanger.Core;

var failed = 0;
var passed = 0;

void Check(string name, bool ok)
{
    if (ok) passed++;
    else { failed++; Console.WriteLine("FAIL  " + name); }
}

// ---- Rating ----
Check("ping 24 ms is good", Rating.Rate(Metric.Ping, 24) == Level.Good);
Check("ping 40 ms (on the limit) is good", Rating.Rate(Metric.Ping, 40) == Level.Good);
Check("ping 60 ms is fair", Rating.Rate(Metric.Ping, 60) == Level.Fair);
Check("ping 150 ms is bad", Rating.Rate(Metric.Ping, 150) == Level.Bad);
Check("2 % loss is fair (OKAY)", Rating.Tag(Rating.Rate(Metric.PacketLoss, 2)) == "OKAY");
Check("0 % loss is GOOD", Rating.Tag(Rating.Rate(Metric.PacketLoss, 0)) == "GOOD");
Check("5 % loss is BAD", Rating.Tag(Rating.Rate(Metric.PacketLoss, 5)) == "BAD");
Check("100 Mbps download is good", Rating.Rate(Metric.Download, 100) == Level.Good);
Check("8 Mbps download is bad", Rating.Rate(Metric.Download, 8) == Level.Bad);
Check("upload 5 Mbps is fair", Rating.Rate(Metric.Upload, 5) == Level.Fair);
Check("format ms", Rating.Format(Metric.Ping, 23.6) == "24 ms");
Check("format small loss", Rating.Format(Metric.PacketLoss, 0.5) == "0.5 %");
Check("format Mbps", Rating.Format(Metric.Download, 18.2) == "18 Mbps");
Check("format slow Mbps", Rating.Format(Metric.Upload, 2.34) == "2.3 Mbps");
Check("every tag has a hover text", Enum.GetValues<Level>().All(l => Rating.TagHelp(l).Length > 20));
Check("every measure has a hover text", Enum.GetValues<Metric>().All(m => Rating.Help(m).Length > 20));

// ---- PingStats ----
var stats = PingStats.From(new double?[] { 20, 30, null, 20 });
Check("loss 25 %", Math.Abs(stats.LossPercent - 25) < 0.001);
Check("average of answers", Math.Abs(stats.AverageMs - 23.333) < 0.01);
Check("jitter = average change", Math.Abs(stats.JitterMs - 10) < 0.001);
Check("min/max", stats.MinMs == 20 && stats.MaxMs == 30);
var none = PingStats.From(new double?[] { null, null });
Check("no answer", none.NoAnswer && none.LossPercent == 100);
Check("empty list does not crash", PingStats.From(Array.Empty<double?>()).LossPercent == 0);

// ---- CheckResult ----
PingStats Good() => PingStats.From(Enumerable.Repeat<double?>(2, 10).ToList());
PingStats Net(double ms, int lost = 0) =>
    PingStats.From(Enumerable.Range(0, 20).Select(i => i < lost ? (double?)null : ms).ToList());

var allGood = new CheckResult(Good(), Net(24), 200, 20, LinkKind.Cable);
Check("all good: overall good", allGood.Overall == Level.Good && allGood.Place == ProblemPlace.None);
Check("main lines: ping, loss, download (owner pick 1A)",
    allGood.MainLines.Select(l => l.Kind).SequenceEqual(new[] { Metric.Ping, Metric.PacketLoss, Metric.Download }));
Check("jitter and upload are under More info", allGood.MoreLines.Select(l => l.Kind).SequenceEqual(new[] { Metric.Jitter, Metric.Upload }));

var wifiLoss = new CheckResult(PingStats.From(new double?[] { 3, null, 40, 2, 5, null, 3, 2, 60, 2 }), Net(30, 2), 80, 10, LinkKind.WiFi);
Check("router loses pings: home network", wifiLoss.Place == ProblemPlace.HomeNetwork);
Check("home network: the place line says inside your home; the causes name the Wi-Fi", wifiLoss.PlaceText!.Contains("inside your home") && Advice.For(wifiLoss, new LinkInfo(LinkKind.WiFi, "x", 866, 90, null))[0].Cause.Contains("Wi-Fi"));
Check("loss headline", wifiLoss.Headline.Contains("lost"));

var ispProblem = new CheckResult(Good(), Net(130), 80, 10, LinkKind.Cable);
Check("router fine, internet slow: past the router", ispProblem.Place == ProblemPlace.Internet);
Check("high ping headline", ispProblem.Headline.Contains("ping is high"));

var noNet = new CheckResult(PingStats.From(new double?[] { null, null }), PingStats.From(new double?[] { null, null }), null, null, LinkKind.None);
Check("nothing answers: no network", noNet.Place == ProblemPlace.NoNetwork && noNet.Overall == Level.Bad);
var noInternet = new CheckResult(Good(), PingStats.From(new double?[] { null, null }), null, null, LinkKind.Cable);
Check("router answers, internet not: no internet", noInternet.Place == ProblemPlace.NoInternet);
Check("no ping line when nothing answers", noInternet.MainLines.All(l => l.Kind != Metric.Ping));
Check("no router known: internet problem", new CheckResult(null, Net(130), null, null, LinkKind.Other).Place == ProblemPlace.Internet);
var home = new CheckResult(Good(), Good(), null, null, LinkKind.WiFi, HomeOnly: true);
Check("offline: home network only", home.Place == ProblemPlace.None && home.Headline.Contains("Go online"));
var homeBad = new CheckResult(Net(3, 4), Net(3, 4), null, null, LinkKind.WiFi, HomeOnly: true);
Check("offline: router loses pings = home network", homeBad.Place == ProblemPlace.HomeNetwork);
var silent = PingStats.From(new double?[] { null, null, null });
var routerSilent = new CheckResult(silent, silent, null, null, LinkKind.Cable, HomeOnly: true);
Check("offline: router does not answer = router silent, not 'no network'", routerSilent.Place == ProblemPlace.RouterSilent);
Check("router silent: no numbers shown", routerSilent.MainLines.Count == 0 && routerSilent.Headline.Contains("does not answer"));
Check("offline, no link: no network", new CheckResult(null, PingStats.From(Array.Empty<double?>()), null, null, LinkKind.None, HomeOnly: true).Place == ProblemPlace.NoNetwork);
Check("online: silent router is not blamed", new CheckResult(silent, Net(130), null, null, LinkKind.Cable).Place == ProblemPlace.Internet);
Check("Nigel line for a silent router", NigelLines.ForResult(routerSilent).Contains("possum"));
Check("Mbps math", Math.Abs(CheckResult.Mbps(25_000_000, TimeSpan.FromSeconds(2)) - 100) < 0.001);
Check("Mbps zero time", CheckResult.Mbps(10, TimeSpan.Zero) == 0);

// ---- Past checks ----
var t0 = new DateTime(2026, 12, 1, 14, 5, 0);
var past = PastCheck.From(ispProblem, t0);
Check("past check keeps numbers only", past.PingMs is > 100 && past.DownloadMbps == 80 && past.Link == LinkKind.Cable);
Check("past check: today", past.When(t0.AddHours(2)) == "Today 14:05");
Check("past check: yesterday", past.When(t0.AddDays(1)) == "Yesterday 14:05");
Check("past check: older date", past.When(t0.AddDays(5)) == "Tue 1 Dec, 14:05");
Check("past check summary", past.Summary.StartsWith("130 ms") && past.Summary.Contains("lost") && past.Summary.Contains("Mbps"));
Check("past check: no answer", PastCheck.From(noNet, t0).Summary == "No answer");
IReadOnlyList<PastCheck> hist = Array.Empty<PastCheck>();
for (var i = 0; i < 25; i++) hist = CheckHistory.Add(hist, past with { Time = t0.AddMinutes(i) });
Check("history keeps 20, newest first", hist.Count == 20 && hist[0].Time == t0.AddMinutes(24));
Check("median odd/even", CheckHistory.Median(new[] { 3.0, 1, 2 }) == 2 && CheckHistory.Median(new[] { 1.0, 2, 3, 4 }) == 2.5);
PastCheck P(double ms, int min) => past with { PingMs = ms, Time = t0.AddMinutes(min) };
Check("trend needs 4 checks", CheckHistory.Trend(new[] { P(90, 3), P(20, 2), P(22, 1) }) is null);
Check("trend higher", CheckHistory.Trend(new[] { P(90, 4), P(20, 3), P(22, 2), P(24, 1) })!.Contains("68 ms higher"));
Check("trend same", CheckHistory.Trend(new[] { P(25, 4), P(20, 3), P(22, 2), P(24, 1) })!.Contains("about the same"));
Check("trend: bad after good = worse than usual", CheckHistory.Trend(new[] { P(25, 4) with { Overall = Level.Bad }, P(20, 3) with { Overall = Level.Good },
    P(22, 2) with { Overall = Level.Good }, P(24, 1) with { Overall = Level.Good } })!.Contains("worse than usual"));
Check("trend ignores one bad old check", CheckHistory.Trend(new[] { P(23, 5), P(20, 4), P(300, 3), P(22, 2), P(24, 1) })!.Contains("about the same"));

// ---- Measured apps (admin check) ----
var measured = AppTraffic.WithMeasures(
    new[] { new AppUse("Browser", 9, null), new AppUse("Game", 2, null) },
    new[] { new AppMeasure("Game", 30_000, 10_000), new AppMeasure("Cloud backup", 1_000_000, 2_000_000), new AppMeasure("Idle", 100, 100) });
Check("measures join by name", measured.Single(a => a.Name == "Game").BytesPerSecond == 40_000);
Check("measured program without connection is listed", measured.Single(a => a.Name == "Cloud backup").Connections == 0);
Check("tiny traffic is not a measure", measured.All(a => a.Name != "Idle") && measured.Single(a => a.Name == "Browser").BytesPerSecond is null);
Check("measured program sorts first", AppTraffic.Top(measured, 1)[0].Name == "Cloud backup");
Check("measured hog is tagged", AppTraffic.IsHogging(measured.Single(a => a.Name == "Cloud backup"), measured));

// ---- Self-update (GitHub Releases) ----
const string releaseJson = """
{"tag_name":"v1.2.0","html_url":"https://github.com/o/r/releases/tag/v1.2.0","assets":[{"name":"LagRanger.exe.sha256","browser_download_url":"https://x/a.sha256","size":64},
{"name":"LagRanger.exe","browser_download_url":"https://x/LagRanger.exe","size":72000000,"digest":"sha256:ABCDEF0123"}]}
""";
var rel = ReleaseInfo.Parse(releaseJson, "LagRanger.exe");
Check("release: version without v", rel?.Version == "1.2.0");
Check("release: the exe file, its size and lower-case sha", rel?.DownloadUrl == "https://x/LagRanger.exe" && rel.Size == 72000000 && rel.Sha256 == "abcdef0123");
Check("release page from the answer", rel?.PageUrl == "https://github.com/o/r/releases/tag/v1.2.0");
Check("release without the exe: null", ReleaseInfo.Parse("""{"tag_name":"v1.0.0","assets":[]}""", "LagRanger.exe") is null);
Check("release without digest: sha null", ReleaseInfo.Parse("""{"tag_name":"v1.0.0","assets":[{"name":"LagRanger.exe","browser_download_url":"u","size":1}]}""", "LagRanger.exe")?.Sha256 is null);
var damaged = false;
try { ReleaseInfo.Parse("{oops", "LagRanger.exe"); } catch (FormatException) { damaged = true; }
Check("damaged answer: FormatException", damaged);
Check("newer version", ReleaseInfo.IsNewer("1.2.0", "1.1.9") && !ReleaseInfo.IsNewer("1.0.0", "1.0.0") && !ReleaseInfo.IsNewer("x", "1.0.0"));

// ---- Causes and fixes ----
var weakWifi = new LinkInfo(LinkKind.WiFi, "x", 300, 30, null);
var strongWifi = new LinkInfo(LinkKind.WiFi, "x", 866, 90, null);
var cable = new LinkInfo(LinkKind.Cable, "x", 1000, null, null);
var homeWifi = new CheckResult(Net(3, 4), Net(30, 4), 50, 10, LinkKind.WiFi);
Check("home problem, weak Wi-Fi: weak signal first", Advice.For(homeWifi, weakWifi)[0].Id == "weak-signal");
Check("weak signal shows the %", Advice.For(homeWifi, weakWifi)[0].Cause.Contains("30 %"));
Check("home problem, strong Wi-Fi: try a cable first", Advice.For(homeWifi, strongWifi)[0].Id == "try-cable");
Check("home problem, cable: bad cable first", Advice.For(homeWifi with { Link = LinkKind.Cable }, cable)[0].Id == "bad-cable");
Check("past router, high ping: busy network + far server", Advice.For(ispProblem, cable).Take(2).Select(f => f.Id).SequenceEqual(new[] { "busy-network", "far-server" }));
var lossy = new CheckResult(Good(), Net(25, 3), 200, 20, LinkKind.Cable);
Check("past router, packet loss: line trouble first", Advice.For(lossy, cable)[0].Id == "line-trouble");
Check("no internet: provider outage first", Advice.For(noInternet, cable)[0].Id == "provider-down");
Check("no network on Wi-Fi: Wi-Fi off first", Advice.For(noNet, LinkInfo.NotConnected)[0].Action == FixAction.OpenWiFiSettings);
Check("router silent: go online", Advice.For(routerSilent, cable).Single().Action == FixAction.GoOnline);
Check("good result: no fixes", Advice.For(new CheckResult(Good(), Good(), 200, 20, LinkKind.Cable), cable).Count == 0);
Check("at most 5 fixes, no doubles", new[] { homeWifi, ispProblem, lossy, noNet, noInternet }.All(r =>
    { var f = Advice.For(r, weakWifi); return f.Count <= Advice.Max && f.Select(x => x.Id).Distinct().Count() == f.Count; }));
Check("every fix has cause, why and todo", typeof(Advice).GetFields().Where(f => f.FieldType == typeof(Fix)).Select(f => (Fix)f.GetValue(null)!)
    .All(f => f.Cause.Length > 0 && f.Why.EndsWith('.') && f.Todo.EndsWith('.')));
Check("fix buttons in title case", Enum.GetValues<FixAction>().Select(a => new Fix("x", "x", "x.", "x.", a).ActionText).OfType<string>().All(TitleCase.Is));

// ---- Wi-Fi or cable ----
Check("cable tip", new LinkInfo(LinkKind.Cable, "x", 1000, null, null).Tip()!.Contains("cable"));
Check("weak Wi-Fi tip", new LinkInfo(LinkKind.WiFi, "x", 300, 30, "5 GHz").Tip()!.Contains("weak"));
Check("Wi-Fi + home problem tip", new LinkInfo(LinkKind.WiFi, "x", 300, 90, null).Tip(wifiLoss)!.Contains("Plug in a cable"));
Check("signal levels", new LinkInfo(LinkKind.WiFi, "x", null, 80, null).SignalLevel == Level.Good
                       && new LinkInfo(LinkKind.WiFi, "x", null, 50, null).SignalLevel == Level.Fair);

// ---- App traffic ----
var apps = new[]
{
    new AppUse("Cloud backup", 3, 2_250_000), new AppUse("Game", 2, 40_000), new AppUse("Browser", 12, 100_000),
    new AppUse("Idle", 0, null),
};
var top = AppTraffic.Top(apps, 5);
Check("top sorts by traffic", top[0].Name == "Cloud backup" && top.Count == 3);
Check("18 Mbps backup is hogging", AppTraffic.IsHogging(top[0], apps));
Check("small app is not hogging", !AppTraffic.IsHogging(top[1], apps));
var counted = AppTraffic.Top(new[] { new AppUse("A", 1, null), new AppUse("B", 9, null) }, 5);
Check("without a measure, sort by connections", counted[0].Name == "B");
var merged = AppTraffic.Merge(new[] { new AppUse("chrome", 4, null), new AppUse("Chrome", 6, null) });
Check("merge processes of one program", merged.Count == 1 && merged[0].Connections == 10 && merged[0].BytesPerSecond is null);

// ---- Title case (family rule 15) ----
Check("title case: Report a Bug", TitleCase.Is("Report a Bug") && !TitleCase.Is("Report a bug"));
Check("title case: first word always capital", TitleCase.Apply("a test") == "A Test");
foreach (var page in Pages.All)
{
    Check($"tab name in title case: {Pages.Title(page)}", TitleCase.Is(Pages.Title(page)));
    Check($"tab has a short line: {page}", Pages.Line(page).Length is > 10 and < 80);
    Check($"tab has a hover text: {page}", Pages.Help(page).Length > 20);
}

// ---- Holidays ----
Check("Easter 2026 = April 5", Holidays.EasterSunday(2026) == new DateOnly(2026, 4, 5));
Check("Thanksgiving 2026 = Nov 26", Holidays.FourthThursdayOfNovember(2026) == new DateOnly(2026, 11, 26));
Check("7 days before Christmas", Holidays.Active(new DateOnly(2026, 12, 18)) == Holiday.Christmas);
Check("8 days before Christmas: none", Holidays.Active(new DateOnly(2026, 12, 17)) == Holiday.None);
Check("Dec 26: Christmas (1 day after)", Holidays.Active(new DateOnly(2026, 12, 26)) == Holiday.Christmas);
Check("Dec 28: New Year is nearer", Holidays.Active(new DateOnly(2026, 12, 28)) == Holiday.NewYear);
Check("Jan 2: New Year", Holidays.Active(new DateOnly(2027, 1, 2)) == Holiday.NewYear);
Check("Jan 3: none", Holidays.Active(new DateOnly(2027, 1, 3)) == Holiday.None);
Check("July 1: 4th of July", Holidays.Active(new DateOnly(2026, 7, 1)) == Holiday.July4);
Check("parse holiday", Holidays.Parse("Halloween") == Holiday.Halloween && Holidays.Parse("nope") is null && Holidays.Parse("none") == Holiday.None);
foreach (var h in Holidays.All)
    Check($"holiday sayings: {h}", NigelLines.ForHoliday(h).Count >= 4);

// ---- Nigel's voice ----
var allLines = NigelLines.Catchphrases.Concat(NigelLines.Idle).Concat(NigelLines.Chase).Concat(NigelLines.Clicked)
    .Concat(Holidays.All.SelectMany(NigelLines.ForHoliday)).ToList();
Check("about 25 idle sayings", NigelLines.Idle.Count >= 25);
Check("Nigel speaks in the first person: never his own name",
    allLines.All(l => !l.Contains("Nigel", StringComparison.OrdinalIgnoreCase)));
Check("lines fit the bubble", allLines.All(l => l.Length <= 90));
Check("no line twice", allLines.Distinct().Count() == allLines.Count);
var rnd = new Random(1);
var first = NigelLines.ForChase(rnd, null);
Check("a new chase line each run", Enumerable.Range(0, 20).All(_ => NigelLines.ForChase(rnd, first) != first));
foreach (var r in new[] { allGood, wifiLoss, ispProblem, noNet, noInternet })
    Check($"result line for {r.Place}", NigelLines.ForResult(r).Length > 10);

// ---- Privacy ----
var dirty = @"Error in C:\Users\Kim\AppData\Local\LagRanger at KIM-PC, router 192.168.1.1, adapter 00-1A-2B-3C-4D-5E, user kim";
var clean = LogText.Clean(dirty, "Kim", "KIM-PC");
Check("log: user folder hidden", !clean.Contains(@"Users\Kim") && clean.Contains(@"Users\<user>"));
Check("log: user name hidden", !clean.Contains("kim", StringComparison.OrdinalIgnoreCase));
Check("log: PC name hidden", !clean.Contains("KIM-PC"));
Check("log: local address hidden", !clean.Contains("192.168.1.1"));
Check("log: hardware address hidden", !clean.Contains("4D-5E"));
Check("log: public test server stays", LogText.Clean("ping 1.1.1.1", "x", "y").Contains("1.1.1.1"));

// ---- Reports ----
var bug = Reports.BugText("It crashed.", "0.1.0", "Windows 11", Enumerable.Range(0, 100).Select(i => "line " + i));
Check("bug report keeps only the last log lines", bug.Contains("line 99") && !bug.Contains("line 39\n"));
Check("bug report without a log", !Reports.BugText("x", "1", "w", null).Contains("Log"));
Check("subject is short", Reports.Subject(new string('a', 100)).Length == 60);

// ---- Tests the user can tick off ----
var empty = PingStats.From(Array.Empty<double?>());
var speedOnly = new CheckResult(null, empty, 900, 40, LinkKind.Cable, PingRun: false);
Check("speed only: no ping lines", speedOnly.MainLines.All(l => l.Kind is Metric.Download) && speedOnly.MoreLines.All(l => l.Kind is Metric.Upload));
Check("speed only, good: fine", speedOnly.Place == ProblemPlace.None);
var slowOnly = new CheckResult(null, empty, 5, 1, LinkKind.Cable, PingRun: false);
Check("speed only, slow: place unknown", slowOnly.Place == ProblemPlace.SpeedOnly && slowOnly.PlaceText!.Contains("Ping"));
Check("speed only, slow: has fixes", Advice.For(slowOnly, new LinkInfo(LinkKind.Cable, "", null, null, null)).Count > 0);
var uploadOnly = new CheckResult(null, empty, null, 30, LinkKind.Cable, PingRun: false);
Check("upload only: upload on the main card", uploadOnly.MainLines.Single().Kind == Metric.Upload);
Check("speed only past check: no 'No answer'", !PastCheck.From(speedOnly, DateTime.Now).Summary.Contains("No answer"));
Check("ping only past check: no speed", !PastCheck.From(new CheckResult(Good(), Net(24), null, null, LinkKind.Cable), DateTime.Now).Summary.Contains("Mbps"));
Check("plain tags", new[] { Level.Good, Level.Fair, Level.Bad }.Select(Rating.Tag).SequenceEqual(new[] { "GOOD", "OKAY", "BAD" }));

var blocked = new CheckResult(Good(), PingStats.From(new double?[] { null, null }), 300, 30, LinkKind.Cable);
Check("pings blocked but speed works: not 'no internet'", blocked.Place == ProblemPlace.PingBlocked && blocked.Overall == Level.Good && !blocked.MainLines.Any(l => l.Kind == Metric.PacketLoss));
var failedSpeed = new CheckResult(null, empty, null, null, LinkKind.Cable, PingRun: false, SpeedFailed: true);
Check("failed speed test is not 'good'", failedSpeed.Overall != Level.Good && failedSpeed.Headline.Contains("could not measure"));
Check("speed only good: modest headline", speedOnly.Headline == "Your speed is good.");

// ---- Measure report ----
var report = MeasureReport.From(new[]
{
    new AppMeasure("Browser", 5_000_000, 100_000), new AppMeasure("browser", 1_000_000, 0),
    new AppMeasure("Chat", 20_000, 10_000), new AppMeasure("Idle", 0, 0), new AppMeasure("Tiny", 50, 0),
}, 10);
Check("report merges programs by name", report.Rows.Count(r => r.Name.Equals("Browser", StringComparison.OrdinalIgnoreCase)) == 1);
Check("report keeps small programs, drops silent ones", report.Rows.Count == 3 && report.Rows.Any(r => r.Name == "Tiny"));
Check("report busiest first + hogging", report.Rows[0].Name == "Browser" && report.Rows[0].Hogging && report.Headline.Contains("Browser"));
Check("report shares add up", Math.Abs(report.Rows.Sum(r => r.SharePercent) - 100) < 0.01);
Check("trickle shows as under 0.1", ReportRow.Speed(0.0004) == "Under 0.1 Mbps");
Check("empty report", MeasureReport.From(Array.Empty<AppMeasure>(), 10).Headline.StartsWith("No program"));

// ---- Fix Common Problems ----
Check("common problems: several", CommonProblems.All.Count >= 5);
Check("common problems: unique ids", CommonProblems.All.Select(p => p.Id).Distinct().Count() == CommonProblems.All.Count);
Check("common problems: each has steps and a button", CommonProblems.All.All(p => p.Steps.Count >= 3 && p.Steps.Any(s => s.Action != FixAction.None)));
Check("every step button has a label", CommonProblems.All.SelectMany(p => p.Steps).Where(s => s.Action != FixAction.None)
    .All(s => new Fix("", "", "", "", s.Action).ActionText is not null));

// ---- 1.1: Lag under load ----
Check("load grades", new[] { 2.0, 20, 45, 150, 300, 500 }.Select(Rating.LoadGrade).SequenceEqual(new[] { "A+", "A", "B", "C", "D", "F" }));
Check("load rise skips the first second", LoadLag.Rise(20, new double[] { 900, 900, 900, 900, 30, 30, 30, 30, 30, 30 }) == 10);
Check("load rise needs a quiet ping", LoadLag.Rise(null, Enumerable.Repeat(50.0, 20).ToList()) is null);
Check("load rise needs enough pings", LoadLag.Rise(20, new double[] { 30, 30, 30, 30, 30 }) is null);
Check("load rise never below 0", LoadLag.Rise(40, Enumerable.Repeat(30.0, 20).ToList()) == 0);
Check("load line format", Rating.Format(Metric.LoadLag, 142) == "+142 ms (grade C)");
var bloat = new CheckResult(Good(), Net(24), 200, 20, LinkKind.Cable, LoadLagMs: 250);
Check("bufferbloat only: LoadOnly place", bloat.Place == ProblemPlace.LoadOnly && bloat.Headline.Contains("busy"));
Check("bufferbloat: fix first", Advice.For(bloat, new LinkInfo(LinkKind.Cable, "", null, null, null))[0].Id == "bufferbloat");
Check("low load lag stays good", new CheckResult(Good(), Net(24), 200, 20, LinkKind.Cable, LoadLagMs: 12).Place == ProblemPlace.None);

// ---- 1.1: Lag Watch ----
var w0 = new DateTime(2026, 12, 2, 20, 0, 0);
var watch = new LagWatchLog(internet: true);
for (var i = 0; i < 600; i++)
{
    double? r = 2, n = 25;
    if (i is >= 100 and < 104) { r = 2; n = 250; }          // past the router
    if (i is >= 300 and < 303) { r = null; n = null; }      // inside the home (router silent too)
    if (i == 450) n = 200;                                  // one second
    if (i == 452) n = 210;                                  // 2 s later: joins the same spike
    watch.Add(new WatchSample(w0.AddSeconds(i), r, n));
}
var ws = watch.Spikes;
Check("watch: usual ping", watch.Usual == 25);
Check("watch: three spikes", ws.Count == 3);
Check("watch: past-router spike", ws[0].Place == SpikePlace.Internet && ws[0].WorstMs == 250 && ws[0].Length.TotalSeconds == 4);
Check("watch: home spike with lost pings", ws[1].Place == SpikePlace.Home && ws[1].Lost == 3 && ws[1].Level == Level.Bad);
Check("watch: close bad seconds join", ws[2].Length.TotalSeconds == 3);
Check("watch: summary", watch.Summary.StartsWith("3 lag spikes in 10 min"));
Check("watch: quiet summary", new Func<bool>(() => { var q = new LagWatchLog(true); for (var i = 0; i < 90; i++) q.Add(new WatchSample(w0.AddSeconds(i), 2, 20)); return q.Summary == "No lag spikes in 1 min. Usual ping 20 ms." && q.Spikes.Count == 0; })());
Check("watch: offline uses the router", new LagWatchLog(false) is var off && off.Main(new WatchSample(w0, 3, null)) == 3);
Check("watch: keeps at most 12 h", new Func<bool>(() => { var big = new LagWatchLog(true); for (var i = 0; i < LagWatchLog.MaxSamples + 10; i++) big.Add(new WatchSample(w0.AddSeconds(i), 1, 1)); return big.Samples.Count == LagWatchLog.MaxSamples; })());
Check("watch: length text", LagWatchLog.Length(TimeSpan.FromMinutes(65)) == "1 h 5 min" && LagWatchLog.Length(TimeSpan.FromSeconds(40)) == "40 s");

Check("watch: silent router says nothing", new Func<bool>(() => { var q = new LagWatchLog(true); for (var i = 0; i < 60; i++) q.Add(new WatchSample(w0.AddSeconds(i), null, i == 30 ? 400 : 20)); return q.Spikes.Single().Place == SpikePlace.Unknown; })());

// ---- 1.1: Game Server Ping ----
Check("regions: unique ids", GameServers.All.Select(r => r.Id).Distinct().Count() == GameServers.All.Count);
Check("regions: every area listed", GameServers.All.All(r => GameServers.Areas.Contains(r.Area)));
var srv = GameServers.All.Select((r, i) => new RegionResult(r, i == 3 ? 12 : i == 5 ? null : 50 + i)).ToList();
Check("regions: best is the lowest", GameServers.Best(srv)!.Region.Id == GameServers.All[3].Id && GameServers.Headline(srv).Contains("12 ms"));
Check("regions: no answer has no level", srv[5].Level is null);
Check("regions: none answered", GameServers.Headline(GameServers.All.Select(r => new RegionResult(r, null)).ToList()).StartsWith("No server"));

// ---- 1.1.1: What's New (family rule 24) ----
Check("whats new: current version only on a first update", WhatsNew.Since(null, "1.1.1") is var n1 && n1.Count == 1 && n1[0].Version == "1.1.1");
Check("whats new: every version since the last one, newest first", WhatsNew.Since("1.0.0", "1.1.1").Select(n => n.Version).SequenceEqual(new[] { "1.1.1", "1.1.0" }));
Check("whats new: nothing for the same version", WhatsNew.Since("1.1.1", "1.1.1").Count == 0);
Check("whats new: no lines of a newer version", WhatsNew.Since("1.1.0", "1.1.0").Count == 0 && WhatsNew.Since(null, "1.1.0").Single().Version == "1.1.0");
Check("whats new: every note has lines", WhatsNew.Notes.All(n => n.Lines.Count > 0 && System.Version.TryParse(n.Version, out _)));
Check("whats new: the program's own version has lines", new Func<bool>(() =>
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "src", "LagRanger.App", "LagRanger.App.csproj"))) dir = dir.Parent;
    if (dir is null) return false;
    var csproj = File.ReadAllText(Path.Combine(dir.FullName, "src", "LagRanger.App", "LagRanger.App.csproj"));
    var version = System.Text.RegularExpressions.Regex.Match(csproj, "<Version>([^<]+)</Version>").Groups[1].Value;
    return WhatsNew.Notes.Any(n => n.Version == version);
})());

Console.WriteLine($"{passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;
