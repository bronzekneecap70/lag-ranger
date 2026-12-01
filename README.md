<p align="center"><img src="assets/icon.png" width="128" alt="Lag Ranger icon"></p>

# Lag Ranger

Finds out why your internet lags. A free, portable Windows program with Network Nigel, a koala ranger who
hugs his router like a gum tree.

- **Run Check**: ping, packet loss and speed in about 20 seconds, and where a problem starts
  (your home network or past your router).
- **What Uses My Internet**: the programs with open internet connections right now.
- **Wi-Fi or Cable**: how your PC connects, the Wi-Fi signal, and one tip.

Lag Ranger never needs admin rights and changes nothing in Windows. Offline, it talks only to your own
router. Online (you decide), it pings Cloudflare (1.1.1.1) and Google (8.8.8.8) and can run Cloudflare's
speed test. It sends nothing about you.

> Work in progress. A full README follows with the first public release.

## Build

Windows build machine (see `.github/workflows/build.yml`):

```
pip install pillow fonttools
python assets/make_art.py
python assets/fetch_fonts.py
dotnet run --project tests/LagRanger.Core.Tests
dotnet publish src/LagRanger.App -c Release -o out
```

`LagRanger.exe --screenshots <folder>` saves every page at three window sizes for a layout check.
`LagRanger.exe --holiday=<name>` previews a holiday costume.

## Licenses

Fonts: Lilita One, Nunito and Jersey 10 (SIL Open Font License 1.1), downloaded at build time.
