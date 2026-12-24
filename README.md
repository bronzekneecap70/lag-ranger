<div align="center">

<img src="assets/icon.png" width="140" alt="Lag Ranger icon: Network Nigel, a pixel-art koala ranger">

# Lag Ranger

**Find the lag. Name the culprit.**
*A free Windows program that tells you why your internet lags, and what to do about it.*

![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6)
![No install](https://img.shields.io/badge/install-none%20needed-2ea44f)
![Read only](https://img.shields.io/badge/changes-none-4FB8FF)
![Free](https://img.shields.io/badge/price-free-A6E22E)

</div>

<p align="center"><a href="../../../PixelPosse"><b>🔥 Part of the Pixel Posse</b></a>: eight free Windows helpers with pixel-art mascots. Get them all in one download.</p>

> [!WARNING]
> **This is a very early version.** Not every feature has been fully tested yet, so please use Lag Ranger at your
> own risk and be careful. Undo buttons are there, but do not count on them.

---

## 🐨 What is this?

Your game stutters, your call breaks up, your stream buffers. Is it your Wi-Fi? Another program? Your internet provider?
Lag Ranger finds out in about 30 seconds and tells you in plain words.

Your guide is **Network Nigel**, a koala ranger in khaki who hugs his router like a gum tree and does not trust
stingrays. While the check runs, Nigel jumps in his jeep and flees a mob of kangaroos.

<p align="center"><img src="docs/screenshots/jeep-chase.png" width="720" alt="The check runs: Nigel drives his jeep, kangaroos chase him"></p>

> **Lag Ranger changes nothing.** It reads and reports. It never changes Windows, your router, your network
> adapter, drivers or other programs. A button can open a Windows Settings page for you, and that is all.

---

## 🧭 What it does

### Run Check

One big button. Tick the tests you want:

- **Ping and packet loss**: Lag Ranger pings your own router and two big internet servers (about 5 seconds).
- **Download speed** and **Upload speed**: a real bandwidth test with Cloudflare's speed test server. Like the big
  speed test sites, it uses several connections at once for a fixed time (10 s down, 8 s up), so a fast line gets
  full. You see the speed live while it runs.

Then you get a short answer:

| Line | What it means |
|---|---|
| **Ping** | How long data takes to get there and back. Low is good for games. |
| **Packet loss** | Data that never arrives. Even 1 % gives lag spikes. |
| **Download** | Your download speed right now. |
| **Lag under load** | How much your ping rises while the speed test fills the line, with a grade from A+ to F. A big rise ("bufferbloat") means games lag whenever someone downloads. |
| *More info* | Jitter (how much the ping jumps), upload speed, and your router's own ping. |

Every line gets a tag: **GOOD**, **OKAY** or **BAD**. Hover over a tag or an ⓘ mark for the details.

Lag Ranger also tells you **where the problem starts**: inside your home (often Wi-Fi) or past your router
(your internet provider or further away).

<p align="center"><img src="docs/screenshots/result.png" width="720" alt="A result with causes and fixes and the list of past checks"></p>

### Lag Watch

Lag that comes and goes is easy to miss with one check. Click **Start Watching** and Lag Ranger pings your router
and the internet once a second, for as long as you want, even while you play. A graph shows every second, and the
**Lag Spikes** list tells you when each spike happened, how long it took, how bad it was, and if it started inside
your home or past your router. Nothing is saved.

<p align="center"><img src="docs/screenshots/lag-watch.png" width="720" alt="Lag Watch with a graph and a list of lag spikes"></p>

### Causes and Fixes

For every problem, Lag Ranger lists the most likely causes, most likely first, each with **why** it happens and
**what you can do**. It uses what it measured: a weak Wi-Fi signal puts "Weak Wi-Fi signal" at the top, a packet
loss past your router puts "Trouble on your provider's line" there. Where a page helps, a button opens it
(for example Wi-Fi Settings).

### Past Checks

Your last 20 results, on this PC only (time and numbers, nothing else). A line tells you if your ping is higher
than usual, so you know if the lag is new or always there.

### What Uses My Internet

The programs with open internet connections right now, the busiest first, and your PC's total download and upload speed.

**Measure Each App** (optional): Windows tells the speed of each program only to programs with admin rights.
When you click the button, Lag Ranger explains this first. Then Windows asks you for permission, and a small helper
with admin rights counts for 10 seconds how much each program downloads and uploads. It reads no data, changes
nothing and closes. Lag Ranger itself never runs with admin rights. While the helper runs, a yellow
**Admin mode is on** box counts down. Then you get a plain **Measure Report**: every program that used the internet,
its download and upload speed and its share of all traffic. A program that uses more than half of your internet
gets the **HOGGING** tag.

<p align="center"><img src="docs/screenshots/apps.png" width="720" alt="What Uses My Internet with measured speeds"></p>

### Game Server Ping

Many online games run their servers in the big cloud data centers of Amazon Web Services. Click **Ping Servers**
and Lag Ranger measures the lag to 16 regions in North America, South America, Europe, Asia and Oceania, and shows
your best region on top. In games that let you pick a region, pick the one with the lowest number.

<p align="center"><img src="docs/screenshots/game-server-ping.png" width="720" alt="Game Server Ping with the best region on top"></p>

### Wi-Fi or Cable

How your PC connects to your router, your Wi-Fi signal, the speed between PC and router, and one tip.

<p align="center"><img src="docs/screenshots/wifi-or-cable.png" width="720" alt="Wi-Fi or Cable"></p>

### Fix Common Problems

Step-by-step fixes for the problems people meet most, easiest first: games lag, slow internet, speed lower than
your plan, video calls that freeze, Wi-Fi drops, lag only in the evening, and no internet at all. Where Lag Ranger
can help, a step has a button (for example Run Check or Wi-Fi Settings). Lag Ranger changes nothing itself.

<p align="center"><img src="docs/screenshots/fix-common-problems.png" width="720" alt="Fix Common Problems with the steps for lagging games"></p>

---

## 🌗 Light, dark and tall screens

Lag Ranger follows the Windows light or dark setting (gear → Theme to choose). Dark is "Southern Cross" (night in
the outback), light is "Outback noon". On a tall (vertical) screen the tabs move to the top. The window always
opens on your main screen.

## 🎃 Holiday costumes

Around Halloween, Christmas, New Year, Valentine's Day, St. Patrick's Day, Easter, the 4th of July and Thanksgiving,
Nigel wears a costume (from 7 days before to 1 day after). Lag Ranger uses only your PC's clock for this.
Gear → Holiday Costumes turns them off.

---

## 🔒 Privacy

Short version: **Lag Ranger measures your connection, not you.**

- ❌ No account, no ads, no tracking.
- ❌ It never sends your user name, your PC name, your list of programs or your results.
- ✅ **Every new copy starts Offline.** Offline, Lag Ranger talks only to your own router. Click **Offline**
  (top left) to go Online. Lag Ranger first shows exactly what it will contact.
- ✅ Online, Lag Ranger connects only for these:

| Feature | What is sent |
|---|---|
| Ping check | Small pings to Cloudflare (1.1.1.1) and Google (8.8.8.8). |
| Lag under load | Small pings to Cloudflare (1.1.1.1) while the speed test runs. |
| Lag Watch | One small ping a second to Cloudflare (1.1.1.1), only while it runs. |
| Game Server Ping | A connection to each region's public Amazon Web Services address, to time it. Nothing else is sent. |
| Download / Upload speed (tick boxes) | Test data (zeros) to and from Cloudflare's speed test, about 18 seconds. A fast line uses more data (about 1 GB at 1000 Mbps). Untick them on a metered connection. |
| Check for updates | A request to GitHub for the newest version. With **Update Now**, it downloads the new LagRanger.exe and checks it (SHA-256) before use. |
| Report a Bug / Request a Feature | Only what you type (you see the full text first), the program version and, if you tick the box, the last lines of the log. |

**Logs:** Lag Ranger writes one small log file per day and deletes it after 7 days. The log has no user name,
no PC name, no addresses. Click the **gear**, then **Open Logs Folder**, to read it.

---

## 🚀 Get started

1. Open the [**Releases**](../../releases/latest) page and download **`LagRanger.exe`**.
2. Double-click it. You do not need to install anything.

**What's new?** See the [change log](CHANGELOG.md). Lag Ranger can update itself: click the **gear**, then
**Check for Updates**, then **Update Now**.

**Requirements:** Windows 10 or 11 (64-bit).

### First start: Chrome and Windows warnings

Lag Ranger is a small free program without a paid certificate, so Chrome and Windows do not know it yet. They show
a warning the first time. The warning does not mean that the file is dangerous.

**Chrome says "LagRanger.exe isn't commonly downloaded"**

1. Open the downloads list (**Ctrl+J**).
2. Click **⋮** (three dots) next to `LagRanger.exe`.
3. Click **Keep**. If Chrome asks again, click **Keep anyway**.

**Windows says "Windows protected your PC"**

1. Click **More info**.
2. Click **Run anyway**.

> Only do this for a copy from the Releases page. Never run a copy from another website.

---

## ⚠️ Good to know

A check shows your connection at that moment. Run it again at another time of day to compare. Speed test results
can be lower than your plan when other devices use the internet.

**Credits:** Fonts [Lilita One](https://fonts.google.com/specimen/Lilita+One), [Nunito](https://fonts.google.com/specimen/Nunito)
and [Jersey 10](https://fonts.google.com/specimen/Jersey+10), used under the SIL Open Font License 1.1 (the license
texts are built into the program). Lag Ranger is part of the **Pixel Posse**, with
[Settings Sensei](../../../SettingsSensei) and [Cowboy Cooling](../../../cowboy-cooling).

<details>
<summary>Build it yourself</summary>

On Windows with the .NET 10 SDK and Python 3:

```
pip install pillow fonttools
python assets/make_art.py
python assets/fetch_fonts.py
dotnet run --project tests/LagRanger.Core.Tests
dotnet publish src/LagRanger.App -c Release -o out
```

</details>

<div align="center">

*No worries, mate. We'll find it.* 🐨

</div>

## 💬 A note from the creator

This program is part of the Pixel Posse, a side project I built to make game settings and everyday PC problems easier to figure out.

A heads-up: I don't have the time to learn all of this on my own, so AI helped write the code. If that's not for you, this is your warning.

This is my first time making something like this, so please be careful. Read what the program tells you before you click, and don't push any changes you're unsure about.

If something could be easier, please send a **Request a Feature**. Your idea might help you and a lot of other people too. If something goes wrong, please send a **Report a Bug** so I can track it down and fix it. You'll find both in the gear menu.

Thanks for giving the posse a try!
