"""Pixel art for Lag Ranger: Network Nigel, his holiday costumes, and the jeep chase.

Writes:
  src/LagRanger.App/Art/NigelArt.g.cs   frames as text rows + one color table (used by the program)
  assets/icon.png, assets/app.ico        program icon (Nigel's head on a dark tile with a sky-blue edge)
  assets/nigel-full.png, nigel-bust.png  reference images (README and the bust in the About box)
  assets/art-preview.png                 every frame side by side, for a quick visual check

Run: python assets/make_art.py   (needs Pillow)
"""
import os
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)

# One color table for every frame. "." is transparent.
PAL = {
    # Nigel
    "K": (14, 18, 22), "G": (150, 158, 168), "g": (112, 120, 132), "W": (236, 238, 242), "w": (196, 200, 208),
    "k": (24, 26, 30), "T": (196, 172, 112), "t": (150, 130, 80), "B": (92, 66, 44), "b": (64, 46, 30),
    "M": (70, 76, 86), "L": (166, 226, 46), "S": (79, 184, 255), "P": (240, 170, 170), "E": (255, 255, 255),
    # costume extras
    "0": (214, 40, 48), "1": (250, 250, 250), "2": (40, 150, 70), "3": (20, 100, 45), "4": (250, 205, 50),
    "5": (240, 110, 160), "6": (60, 90, 210), "7": (130, 84, 44), "8": (240, 140, 40), "9": (30, 30, 34),
    "*": (150, 154, 168), "~": (250, 180, 200), "^": (90, 60, 30), ":": (60, 160, 230), "<": (200, 150, 110),
    # jeep chase
    "O": (110, 118, 60), "o": (80, 86, 42), "Y": (255, 216, 77), "R": (176, 104, 58), "r": (128, 72, 38),
    "C": (232, 200, 160), "V": (86, 150, 80), "v": (60, 110, 58), "&": (226, 220, 206),
}


class C:
    def __init__(s, w, h): s.w, s.h = w, h; s.g = [["."] * w for _ in range(h)]

    def p(s, x, y, c):
        if 0 <= x < s.w and 0 <= y < s.h: s.g[y][x] = c

    def r(s, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): s.p(x, y, c)

    def circ(s, cx, cy, rad, c):
        for y in range(cy - rad, cy + rad + 1):
            for x in range(cx - rad, cx + rad + 1):
                if (x - cx) ** 2 + (y - cy) ** 2 <= rad * rad + rad: s.p(x, y, c)

    def line(s, x0, y0, x1, y1, c):
        n = max(abs(x1 - x0), abs(y1 - y0), 1)
        for i in range(n + 1): s.p(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), c)

    def outline(s, oc="K"):
        out = [row[:] for row in s.g]
        for y in range(s.h):
            for x in range(s.w):
                if s.g[y][x] != ".": continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < s.w and 0 <= yy < s.h and s.g[yy][xx] != ".": out[y][x] = oc; break
        s.g = out

    def copy(s):
        c = C(s.w, s.h); c.g = [row[:] for row in s.g]; return c

    def rows(s): return ["".join(r) for r in s.g]

    def img(s, k=1):
        im = Image.new("RGBA", (s.w * k, s.h * k), (0, 0, 0, 0))
        for y, row in enumerate(s.g):
            for x, c in enumerate(row):
                if c != ".":
                    for yy in range(k):
                        for xx in range(k): im.putpixel((x * k + xx, y * k + yy), PAL[c] + (255,))
        return im


# ---------------- Network Nigel ----------------
def nigel():
    c = C(46, 62)
    c.circ(10, 9, 6, "G"); c.circ(10, 9, 3, "W"); c.circ(33, 9, 6, "G"); c.circ(33, 9, 3, "W")      # fluffy ears
    c.r(12, 6, 31, 23, "G"); c.r(10, 9, 33, 20, "G"); c.r(30, 7, 33, 21, "g")                         # head
    c.r(15, 12, 16, 13, "k"); c.p(15, 12, "E"); c.r(27, 12, 28, 13, "k"); c.p(27, 12, "E")            # eyes
    c.r(19, 11, 24, 18, "k"); c.r(18, 12, 25, 17, "k"); c.p(20, 12, "M")                              # big koala nose
    c.r(19, 20, 24, 20, "g"); c.r(20, 21, 23, 21, "P")                                                # smile
    c.r(12, 16, 14, 18, "W"); c.r(29, 16, 31, 18, "w")                                                # cheeks
    c.r(17, 24, 26, 25, "G"); c.r(10, 26, 33, 41, "T"); c.r(31, 26, 33, 41, "t")                      # khaki ranger shirt
    c.r(19, 26, 24, 29, "W"); c.r(20, 26, 23, 27, "G")
    c.r(13, 29, 17, 31, "t"); c.r(26, 29, 30, 31, "t"); c.r(21, 30, 22, 41, "t")
    c.r(6, 26, 9, 31, "T"); c.r(6, 32, 9, 38, "G"); c.r(6, 39, 9, 40, "g")                            # arms
    c.r(34, 26, 37, 31, "t"); c.r(34, 32, 37, 37, "G")
    c.line(14, 26, 18, 33, "k"); c.line(29, 26, 25, 33, "k")                                          # binoculars
    c.r(17, 33, 20, 37, "k"); c.r(23, 33, 26, 37, "k"); c.r(21, 34, 22, 35, "k"); c.p(18, 36, "S"); c.p(24, 36, "S")
    c.r(11, 42, 32, 49, "T"); c.r(30, 42, 32, 49, "t"); c.r(21, 45, 22, 49, ".")                      # shorts, belt
    c.r(10, 42, 33, 43, "B"); c.r(20, 42, 23, 43, "M")
    c.r(13, 50, 18, 53, "G"); c.r(25, 50, 30, 53, "G")                                                # legs, socks, boots
    c.r(12, 54, 19, 55, "w"); c.r(24, 54, 31, 55, "w")
    c.r(11, 56, 19, 60, "B"); c.r(24, 56, 32, 60, "B"); c.r(11, 60, 19, 60, "b"); c.r(24, 60, 32, 60, "b")
    c.r(36, 28, 37, 50, "M"); c.r(42, 28, 43, 50, "M")                                                # router he hugs
    c.r(34, 50, 45, 56, "k"); c.r(35, 51, 44, 51, "M"); [c.p(x, 54, "L") for x in (36, 38, 40)]
    c.r(36, 27, 37, 27, "L"); c.r(42, 27, 43, 27, "L")
    c.r(33, 36, 41, 39, "G")
    c.outline(); return c


PAD = 14


class Look:
    """Nigel on a bigger canvas, so hats and props can reach past the base sprite. Layers get their own outline."""
    def __init__(s):
        base = nigel()
        s.c = C(base.w + 2 * PAD, base.h + 2 * PAD)
        for y in range(base.h):
            for x in range(base.w): s.c.g[y + PAD][x + PAD] = base.g[y][x]

    def front(s, draw):
        l = C(s.c.w, s.c.h); draw(Pen(l)); l.outline()
        for y in range(s.c.h):
            for x in range(s.c.w):
                if l.g[y][x] != ".": s.c.g[y][x] = l.g[y][x]

    def recolor(s, mapping, box):
        for y in range(s.c.h):
            for x in range(s.c.w):
                bx, by = x - PAD, y - PAD
                if box[0] <= bx <= box[2] and box[1] <= by <= box[3] and s.c.g[y][x] in mapping:
                    s.c.g[y][x] = mapping[s.c.g[y][x]]

    def clear(s, x0, y0, x1, y1): s.c.r(x0 + PAD, y0 + PAD, x1 + PAD, y1 + PAD, ".")


class Pen:
    def __init__(s, c): s.c = c
    def p(s, x, y, k): s.c.p(x + PAD, y + PAD, k)
    def r(s, x0, y0, x1, y1, k): s.c.r(x0 + PAD, y0 + PAD, x1 + PAD, y1 + PAD, k)
    def line(s, x0, y0, x1, y1, k): s.c.line(x0 + PAD, y0 + PAD, x1 + PAD, y1 + PAD, k)

    def santa(s, x0, x1, base, tipx, tipy):
        for y in range(tipy, base):
            t = (y - tipy) / max(1, base - tipy)
            a = round(tipx + (x0 - tipx) * t); b = round(tipx + (x1 - tipx) * t)
            s.r(min(a, b), y, max(a, b), y, "0")
        s.r(x0 - 1, base, x1 + 1, base + 1, "1"); s.r(tipx - 1, tipy - 2, tipx + 1, tipy, "1")

    def party(s, cx, base, h=9):
        for y in range(base - h, base + 1):
            half = (y - (base - h)) * 4 // h
            s.r(cx - half, y, cx + half, y, "6" if (y // 2) % 2 else "5")
        s.r(cx - 1, base - h - 2, cx + 1, base - h - 1, "4")

    def shamrock(s, x, y):
        for dx, dy in ((-2, 0), (1, 0), (0, -2)): s.r(x + dx, y + dy, x + dx + 1, y + dy + 1, "2")
        s.p(x, y + 2, "3"); s.p(x, y + 3, "3")

    def flag(s, x, y, w=8, h=6):
        s.r(x - 1, y, x - 1, y + h + 8, "7")
        for i in range(h): s.r(x, y + i, x + w, y + i, "0" if i % 2 == 0 else "1")
        s.r(x, y, x + 3, y + 2, "6"); s.p(x + 1, y + 1, "1")


HOLIDAYS = ["halloween", "christmas", "newyear", "valentine", "stpatrick", "easter", "july4", "thanksgiving"]


def costume(h):
    L = Look()
    if h == "halloween":      # drop bear: fangs, red eyes, claws
        L.recolor({"E": "0"}, (14, 11, 29, 14))
        L.front(lambda p: (p.r(19, 21, 19, 23, "1"), p.r(24, 21, 24, 23, "1"),
                           [p.p(x, 41, "1") for x in (6, 8)], [p.p(x, 38, "1") for x in (34, 36)]))
    elif h == "christmas":    # Aussie summer Christmas: Santa hat, board shorts, flip-flops
        L.recolor({"T": ":", "t": "6"}, (10, 42, 33, 49)); L.recolor({"B": "G", "b": "8"}, (10, 56, 33, 61))
        L.front(lambda p: (p.santa(14, 29, 5, 33, -4), [p.p(x, 45, "8") for x in range(12, 32, 3)], p.p(15, 57, "8"), p.p(28, 57, "8")))
    elif h == "newyear":
        L.front(lambda p: p.party(21, 5, 9))
    elif h == "valentine":    # heart-shaped router
        L.clear(33, 49, 46, 57)
        L.front(lambda p: (p.r(34, 49, 37, 50, "5"), p.r(41, 49, 44, 50, "5"), p.r(33, 51, 45, 53, "5"), p.r(35, 54, 43, 55, "5"),
                           p.r(37, 56, 41, 57, "5"), p.r(39, 58, 39, 58, "5"), [p.p(x, 52, "L") for x in (37, 39, 41)]))
    elif h == "stpatrick":    # green ranger shirt, shamrock
        L.recolor({"T": "2", "t": "3"}, (6, 24, 37, 41)); L.front(lambda p: p.shamrock(28, 31))
    elif h == "easter":       # Easter Bilby ears
        L.front(lambda p: [(p.r(x, -12, x + 3, 5, "*"), p.r(x + 1, -10, x + 2, 3, "~")) for x in (15, 25)])
    elif h == "july4":        # confused, in a cowboy hat, small flag
        L.front(lambda p: (p.r(13, -2, 30, 4, "^"), p.r(6, 4, 37, 6, "^"), p.p(6, 3, "^"), p.p(37, 3, "^"),
                           p.r(13, 3, 30, 3, "7"), p.flag(3, 22, 6, 4)))
    elif h == "thanksgiving": # eucalyptus pie
        L.front(lambda p: (p.r(0, 37, 10, 40, "<"), p.r(1, 36, 9, 36, "8"), p.p(2, 35, "2"), p.p(5, 34, "2"),
                           p.p(8, 35, "2"), p.r(4, 35, 6, 35, "3")))
    return L.c


def blink(c):
    """Closed eyes: the eye pixels become fur, with a dark lash line."""
    b = c.copy()
    for (x0, x1) in ((15, 16), (27, 28)):
        b.r(x0 + PAD, 12 + PAD, x1 + PAD, 13 + PAD, "G"); b.r(x0 + PAD, 13 + PAD, x1 + PAD, 13 + PAD, "k")
    return b


def crop_all(frames):
    """Crops every frame to the same box (the union of all frames), so the frames line up."""
    x0 = y0 = 10 ** 6; x1 = y1 = -1
    for c in frames.values():
        for y, row in enumerate(c.g):
            for x, ch in enumerate(row):
                if ch != ".": x0, y0, x1, y1 = min(x0, x), min(y0, y), max(x1, x), max(y1, y)
    out = {}
    for name, c in frames.items():
        n = C(x1 - x0 + 1, y1 - y0 + 1)
        n.g = [row[x0:x1 + 1] for row in c.g[y0:y1 + 1]]
        out[name] = n
    return out


# ---------------- Jeep chase ----------------
def driver():
    """Nigel's head over the windscreen, looking back at the kangaroos."""
    c = C(19, 16)
    c.circ(3, 3, 3, "G"); c.circ(3, 3, 1, "W"); c.circ(15, 3, 3, "G"); c.circ(15, 3, 1, "W")
    c.r(3, 2, 15, 12, "G"); c.r(2, 4, 16, 10, "G")
    c.r(4, 6, 5, 6, "E"); c.r(4, 7, 5, 7, "k"); c.r(13, 6, 14, 6, "E"); c.r(13, 7, 14, 7, "k")   # wide, worried eyes
    c.r(7, 6, 11, 10, "k"); c.p(8, 7, "M")
    c.r(8, 12, 10, 12, "P")                                                                     # "oh no" mouth
    c.r(4, 13, 14, 15, "T"); c.r(8, 13, 10, 14, "W")
    c.outline(); return c


def jeep():
    c = C(36, 12)
    c.r(1, 4, 31, 8, "O"); c.r(1, 8, 33, 8, "o"); c.r(30, 5, 33, 7, "O"); c.p(32, 6, "Y")      # body, bonnet, headlight
    c.line(10, 0, 13, 3, "S"); c.line(11, 0, 14, 3, "S"); c.r(10, 0, 10, 3, "k")               # windscreen
    c.r(1, 9, 33, 9, "M"); c.r(2, 3, 30, 3, "o")
    c.r(14, 5, 22, 6, "o")                                                                       # door line
    c.r(0, 6, 0, 8, "k"); c.r(34, 8, 34, 9, "M")                                                 # spare wheel mount, bumper
    c.outline(); return c


def wheel(turn):
    c = C(7, 7)
    c.circ(3, 3, 3, "k"); c.r(2, 2, 4, 4, "M")
    c.p(3, 1 if turn else 3, "&"); c.p(3, 5 if turn else 3, "&")
    if not turn: c.p(1, 3, "&"); c.p(5, 3, "&")
    return c


def roo(air):
    """Kangaroo facing right. air=True: mid-hop, legs stretched back. air=False: landing crouch."""
    c = C(24, 24)
    c.line(9, 16, 1, 22, "R"); c.line(9, 17, 2, 22, "R"); c.line(8, 17, 1, 23, "r")              # thick tail
    c.circ(10, 14, 4, "R")                                                                       # haunch
    c.circ(14, 10, 3, "R"); c.r(15, 9, 16, 13, "C")                                              # chest, pale belly
    c.r(15, 6, 17, 8, "R")                                                                       # neck
    c.circ(18, 4, 2, "R"); c.r(19, 4, 22, 6, "R"); c.p(22, 4, "K"); c.p(18, 3, "K")              # head, snout, nose, eye
    c.r(16, 0, 16, 2, "R"); c.r(18, 0, 18, 1, "r")                                               # ears
    c.line(17, 10, 19, 12, "r")                                                                  # little arm
    if air:
        c.line(10, 18, 7, 21, "r"); c.line(11, 18, 8, 21, "r"); c.r(3, 21, 8, 22, "r")           # legs back
    else:
        c.r(9, 18, 12, 20, "r"); c.r(9, 21, 17, 22, "r")                                         # feet flat
    c.outline(); return c


def gum_tree():
    c = C(16, 18)
    c.circ(5, 4, 4, "V"); c.circ(10, 3, 4, "V"); c.circ(8, 6, 4, "V"); c.p(6, 3, "v"); c.p(10, 6, "v"); c.p(4, 6, "v")
    c.r(7, 9, 8, 17, "&"); c.line(8, 11, 11, 8, "&"); c.p(7, 13, "*")
    c.outline(); return c


# ---------------- icon and reference images ----------------
ICON_BG, ICON_EDGE = (23, 35, 45), (79, 184, 255)


def icon(base):
    head = base.img(1).crop((2, 2, 44, 40))
    n = 44
    tile = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    edge = lambda x, y: min(x, n - 1 - x, y, n - 1 - y) == 0 or min(x, n - 1 - x) + min(y, n - 1 - y) == 2
    for y in range(n):
        for x in range(n):
            if min(x, n - 1 - x) + min(y, n - 1 - y) >= 2: tile.putpixel((x, y), (ICON_EDGE if edge(x, y) else ICON_BG) + (255,))
    tile.alpha_composite(head, ((n - head.width) // 2, n - 1 - head.height))
    for y in range(n):
        for x in range(n):
            if tile.getpixel((x, y))[3] and edge(x, y): tile.putpixel((x, y), ICON_EDGE + (255,))
    big = tile.resize((264, 264), Image.NEAREST)
    big.save(os.path.join(HERE, "app.ico"), sizes=[(z, z) for z in (16, 24, 32, 48, 64, 128, 256)])
    big.resize((256, 256), Image.NEAREST).save(os.path.join(HERE, "icon.png"))


def bust(base):
    b = base.copy()
    for x in range(35, 46): b.g[25][x] = "."
    for y in range(26, 34):
        for x in range(34, 46): b.g[y][x] = "."
        b.g[y][34] = "K"
    n = C(44, 34); n.g = [row[2:46] for row in b.g[:34]]
    return n


def cs_frames(frames):
    lines = []
    for name, c in frames.items():
        lines.append(f'        ["{name}"] = new[]\n        {{')
        lines += [f'            "{r}",' for r in c.rows()]
        lines.append("        },")
    return "\n".join(lines)


def main():
    base = nigel()
    nigel_frames = {"nigel": Look().c}
    for h in HOLIDAYS: nigel_frames["nigel_" + h] = costume(h)
    for k in list(nigel_frames): nigel_frames[k + "_blink"] = blink(nigel_frames[k])
    nigel_frames = crop_all(nigel_frames)
    other = {"bust": bust(base), "driver": driver(), "jeep": jeep(), "wheel_a": wheel(True), "wheel_b": wheel(False),
             "roo_air": roo(True), "roo_land": roo(False), "gum_tree": gum_tree()}
    frames = {**nigel_frames, **other}
    used = sorted({ch for c in frames.values() for row in c.g for ch in row if ch != "."})
    colors = "\n".join(f"        ['{ch}'] = 0x{PAL[ch][0]:02X}{PAL[ch][1]:02X}{PAL[ch][2]:02X}," for ch in used)
    cs = f"""// <auto-generated>
// Made by assets/make_art.py. Do not edit by hand: change the script and run it again.
// </auto-generated>
namespace LagRanger.App.Art;

/// <summary>Network Nigel and the jeep chase, as rows of color letters ("." = transparent).</summary>
internal static class NigelArt
{{
    public static readonly IReadOnlyDictionary<char, uint> Colors = new Dictionary<char, uint>
    {{
{colors}
    }};

    public static readonly IReadOnlyDictionary<string, string[]> Frames = new Dictionary<string, string[]>
    {{
{cs_frames(frames)}
    }};
}}
"""
    with open(os.path.join(ROOT, "src", "LagRanger.App", "Art", "NigelArt.g.cs"), "w", encoding="utf-8", newline="\n") as f:
        f.write(cs)

    icon(base)
    nigel_frames["nigel"].img(8).save(os.path.join(HERE, "nigel-full.png"))
    other["bust"].img(8).save(os.path.join(HERE, "nigel-bust.png"))

    # preview sheet
    imgs = [c.img(3) for c in frames.values()]
    w = sum(i.width for i in imgs) + 6 * len(imgs); h = max(i.height for i in imgs)
    sheet = Image.new("RGBA", (w, h + 6), (126, 200, 245, 255)); x = 0
    for i in imgs: sheet.alpha_composite(i, (x, h - i.height)); x += i.width + 6
    sheet.save(os.path.join(HERE, "art-preview.png"))


if __name__ == "__main__":
    main()
