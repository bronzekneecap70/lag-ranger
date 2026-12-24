# Changelog

## 1.1.3

- Now built on .NET 10, Microsoft's current long-term version, so it gets Windows security fixes again (support for .NET 8 ended in November 2026).

## 1.1.2
Security fix:
- **Measure Each App**: the helper with admin rights now writes only a new result file with a name that Lag Ranger
  made, in Lag Ranger's own folder, and never through a folder link. Before, another program on the PC could point
  it at a different file.

## 1.1.1
Fixes:
- **Speed test**: when one connection to the speed test server stopped at the start, the whole test could say
  "could not measure". Now the other connections give the speed.
- **What Uses My Internet**: a program could show the name of an older, closed program (Windows reuses program
  numbers). Names now stay right.
- **Lag Watch**: going offline now stops a watch that pings the internet. Offline with no router found, Lag
  Ranger now says so instead of showing one long lag spike.
- **What's New**: a short pop-up after every update lists what changed.

## 1.1.0
- **Lag Watch** (new tab): pings once a second for as long as you want, with a graph and a list of lag spikes
  (when, how long, how bad, inside your home or past your router).
- **Lag under load**: the speed test now also measures how much your ping rises while the line is full, with a
  grade from A+ to F, and gives fixes for "bufferbloat".
- **Game Server Ping** (new tab): the lag to 16 cloud regions where many online games run their servers, best region first.

## 1.0.0
First public release.
- **Run Check**: ping, packet loss, jitter and speed, and where a problem starts (your home network or past
  your router). Tick the tests you want. The speed test uses several connections at once, like the big speed
  test sites, and shows the speed live. Nigel flees the kangaroos in his jeep while the check runs.
- **Causes and Fixes**: for every problem, the most likely causes, why they happen and what you can do.
- **Past Checks**: your last 20 results, with "higher than usual" when your ping changes.
- **What Uses My Internet**: programs with open internet connections and the PC's total speed.
  Optional **Measure Each App** (admin for 10 seconds, after you agree) gives a plain report of each program's speed.
- **Fix Common Problems**: step-by-step fixes for lag, slow internet, Wi-Fi drops, broken calls and more.
- **Wi-Fi or Cable**: connection type, Wi-Fi signal, speed to your router.
- Light and dark themes, tall-screen layout, holiday costumes, logs (7 days), Report a Bug, Request a Feature,
  Check for Updates (self-update from GitHub Releases).
