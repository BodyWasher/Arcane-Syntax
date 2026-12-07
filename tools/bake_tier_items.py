"""Bakes the art that differs only by book tier color: book seals, scrolls, the editor spread and the spell wheel.

    python tools/bake_tier_items.py            # everything
    python tools/bake_tier_items.py seals      # seals only
    python tools/bake_tier_items.py scrolls    # scrolls only
    python tools/bake_tier_items.py spreads    # book spreads only
    python tools/bake_tier_items.py wheel      # spell wheel only
    python tools/bake_tier_items.py tabs       # editor tabs only (spell pages, effect filters)
    python tools/bake_tier_items.py tier5      # tier V only: seal, scroll, spread, wheel, blank glyphs
    python tools/bake_tier_items.py blanks     # blank glyphs only (tier background + grey rim)

The source art lives in Private/ (Seals/SealDef.aseprite, Scrolls/Scroll.png). Those files are the author's and are
not in the repository; only the outputs are. Aseprite is needed for seals.

Seals: the ribbon layer "def" of SealDef.aseprite is exported with Aseprite and recolored to the tier's book leather,
then the numeral layer (1-4) is drawn on top -> Items/BookSeals/<Tier>Seal.png. Each tier has one leather hue;
brightness and saturation grow linearly with the source ribbon brightness. The anchor pairs below give the exact
colors and the lines used for new tones (the outline).

Scrolls: Private/Scrolls/Scroll.png has a ribbon drawn in 4 reds. They are replaced with light leather tones of the
tier's book (brightness x1.45 on tiers 1-3 so dark leather does not merge with the outline) ->
Items/Scrolls/ScrollTier<N>.png, scaled x2 like the book icons.

Tier V is pearl instead of one leather: diagonal color shifts (blue, mint, lilac, pink, peach), brightness by the
tone rank of the source. The same look is used for the tier V book cover and slot background. The tier V seal takes
its numeral V from layer "5" of the seal file if present, otherwise from the built-in one. The tier V blank glyph is
the tier V slot background plus a grey rim (`blanks`).

Spreads: Assets/UI/Book/Spread.png is the Novice book spread (brown leather). Its leather (red-brown tones, not paper
or gold) takes the hue of the tier's book cover, with saturation and brightness scaled in proportion. The tier 4
(spectral) result is toned down, because its cover is twice as bright and the bar turned neon ->
Assets/UI/Book/Spread_Tier<N>.png.
"""
import colorsys
import math
import subprocess
import sys
import tempfile
from collections import Counter
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
ASEPRITE = Path(r"C:\Program Files (x86)\Steam\steamapps\common\Aseprite\Aseprite.exe")
BOOKS = ["Novice", "Apprentice", "Mage", "Archmage"]

# source ribbon color (layer def) -> seal color for the tier
SEAL_ANCHORS = {
    "Novice": {(20, 30, 46): (60, 39, 24), (24, 36, 53): (70, 45, 28), (27, 40, 60): (79, 51, 32), (27, 41, 59): (78, 50, 32),
               (32, 49, 70): (93, 60, 38), (34, 51, 73): (97, 63, 39), (36, 53, 78): (104, 67, 42)},
    "Apprentice": {(20, 30, 46): (30, 45, 67), (24, 36, 53): (35, 52, 78), (27, 40, 60): (40, 59, 88), (27, 41, 59): (39, 58, 87),
                   (32, 49, 70): (47, 69, 104), (34, 51, 73): (49, 73, 109), (36, 53, 78): (52, 77, 116)},
    "Mage": {(20, 30, 46): (59, 30, 74), (24, 36, 53): (69, 35, 86), (27, 40, 60): (78, 39, 97), (27, 41, 59): (77, 39, 96),
             (32, 49, 70): (91, 46, 114), (34, 51, 73): (96, 48, 119), (36, 53, 78): (102, 51, 127)},
    "Archmage": {(20, 30, 46): (33, 80, 80), (24, 36, 53): (43, 105, 105), (27, 40, 60): (52, 127, 127), (27, 41, 59): (51, 125, 125),
                 (32, 49, 70): (66, 161, 161), (34, 51, 73): (70, 172, 172), (36, 53, 78): (81, 184, 184)},
}
SCROLL_LIFT = [1.45, 1.45, 1.45, 1.0]

# Set by the `tier5` argument: bake tier V only. Scrolls and spreads for tiers I-IV take their colors from the book
# icons, so a rerun after redrawing the books would change them.
ONLY_V = False

# ---- tier V pearl (book V, slot V background) ----
PEARL_DEEP = [(84, 170, 206), (92, 190, 176), (128, 112, 206), (196, 108, 178), (214, 140, 150), (120, 150, 210)]
PEARL_SLOT = [(150, 226, 240), (170, 244, 232), (196, 190, 246), (244, 186, 226), (255, 214, 196), (196, 210, 246)]
PEARL = [tuple(d[i] + (s[i] - d[i]) * 0.68 for i in range(3)) for d, s in zip(PEARL_DEEP, PEARL_SLOT)]
PEARL_DARK = (74, 64, 112)
PEARL_RIM = (98, 86, 140)


def pearl_hue(t, pal=None):
    pal = pal or PEARL
    t %= 1
    n = len(pal)
    j = t * n
    a = int(j) % n
    b = (a + 1) % n
    k = j - int(j)
    k = k * k * (3 - 2 * k)
    return [pal[a][i] + (pal[b][i] - pal[a][i]) * k for i in range(3)]


def pearl(x, y, q, scale=6.0, low=0.52, pal=None):
    """Pearl color at a point. q is relative brightness (0 shadow, 1 light), scale is the wave width in pixels."""
    if q < 0.12:
        return PEARL_RIM
    t = (x * 0.55 + y * 0.35) / scale + 0.12 * math.sin(y * 0.9 * 6 / scale + x * 0.4 * 6 / scale) + q * 0.25
    h = pearl_hue(t, pal)
    shade = low + (1 - low) * min(1, (q - 0.12) / 0.75)
    return tuple(round(PEARL_DARK[i] + (h[i] - PEARL_DARK[i]) * shade) for i in range(3))


def pearl_recolor(img, pick, scale=6.0, low=0.52, by_value=False, top=1.0, pal=None):
    """Recolor to pearl the pixels for which pick(c) is true. q is the brightness rank among them (few tones, like
    the ribbon) or, with by_value, the brightness itself from darkest to lightest (many noisy tones, like the spread
    leather, where ranks would turn noise into speckle). top caps q (lower is darker)."""
    px = img.load()
    tones = sorted({px[x, y][:3] for y in range(img.height) for x in range(img.width) if px[x, y][3] and pick(px[x, y])},
                   key=lambda c: hsv(c)[2])
    if by_value:
        v0, v1 = hsv(tones[0])[2], hsv(tones[-1])[2]
        rank = {c: 0.13 + 0.87 * (hsv(c)[2] - v0) / max(1e-6, v1 - v0) for c in tones}
    else:
        rank = {c: i / max(1, len(tones) - 1) for i, c in enumerate(tones)}
    rank = {c: q if q < 0.12 else min(q, top) for c, q in rank.items()}
    for y in range(img.height):
        for x in range(img.width):
            c = px[x, y]
            if c[3] and c[:3] in rank:
                px[x, y] = pearl(x, y, rank[c[:3]], scale, low, pal) + (c[3],)
    return img


# Numeral V of the seal, used when the seal file has no layer "5". The gold is brighter than for numerals 1-4
# so it stays visible on pearl.
SEAL_V = {(7, 5): (255, 222, 112), (11, 5): (255, 222, 112),
          (7, 6): (255, 222, 112), (11, 6): (255, 222, 112), (8, 7): (255, 222, 112), (10, 7): (255, 222, 112),
          (8, 8): (255, 236, 140), (10, 8): (255, 236, 140), (9, 9): (255, 244, 170)}


def hsv(c):
    return colorsys.rgb_to_hsv(*(v / 255 for v in c[:3]))


def rgb(h, s, v):
    return tuple(round(q * 255) for q in colorsys.hsv_to_rgb(h, max(0, min(1, s)), max(0, min(1, v))))


def fit(xs, ys):
    n = len(xs)
    mx, my = sum(xs) / n, sum(ys) / n
    a = sum((x - mx) * (y - my) for x, y in zip(xs, ys)) / max(1e-9, sum((x - mx) ** 2 for x in xs))
    return a, my - a * mx


def recolor_seal(ribbon, anchors):
    xs = [hsv(k)[2] for k in anchors]
    av, bv = fit(xs, [hsv(v)[2] for v in anchors.values()])
    a_s, b_s = fit(xs, [hsv(v)[1] for v in anchors.values()])
    hue = sum(hsv(v)[0] for v in anchors.values()) / len(anchors)
    out = Image.new("RGBA", ribbon.size, (0, 0, 0, 0))
    for y in range(ribbon.height):
        for x in range(ribbon.width):
            c = ribbon.getpixel((x, y))
            if not c[3]:
                continue
            if c[:3] in anchors:
                col = anchors[c[:3]]
            else:
                v = hsv(c)[2]
                col = rgb(hue, a_s * v + b_s, av * v + bv)
            out.putpixel((x, y), col + (255,))
    return out


def seals():
    src = ROOT / "Private" / "Seals" / "SealDef.aseprite"
    with tempfile.TemporaryDirectory() as tmp:
        subprocess.run([str(ASEPRITE), "-b", "--all-layers", "--split-layers", str(src), "--save-as", f"{tmp}/{{layer}}.png"],
                       check=True, capture_output=True)
        ribbon = Image.open(f"{tmp}/def.png").convert("RGBA")
        for i, book in ([] if ONLY_V else enumerate(BOOKS)):
            seal = recolor_seal(ribbon, SEAL_ANCHORS[book])
            seal.alpha_composite(Image.open(f"{tmp}/{i + 1}.png").convert("RGBA"))
            dst = ROOT / "Items" / "BookSeals" / f"{book}Seal.png"
            seal.save(dst)
            print(dst.relative_to(ROOT), seal.size)
        # tier V: pearl ribbon, numeral V
        seal = pearl_recolor(ribbon.copy(), lambda c: True, scale=5.0, low=0.4, top=0.7)
        five = Path(tmp) / "5.png"
        if five.exists():
            seal.alpha_composite(Image.open(five).convert("RGBA"))
        else:
            for (x, y), col in SEAL_V.items():
                seal.putpixel((x, y), col + (255,))
        # darken the ribbon around the numeral so the gold does not get lost on light pearl
        digit = {(x, y) for y in range(seal.height) for x in range(seal.width) if seal.getpixel((x, y))[:3] in set(SEAL_V.values())}
        for y in range(seal.height):
            for x in range(seal.width):
                c = seal.getpixel((x, y))
                if c[3] and (x, y) not in digit and any((x + a, y + b) in digit for a in (-1, 0, 1) for b in (-1, 0, 1)):
                    seal.putpixel((x, y), tuple(round(v * 0.85) for v in c[:3]) + (255,))
        dst = ROOT / "Items" / "BookSeals" / "GreatestWizardSeal.png"
        seal.save(dst)
        print(dst.relative_to(ROOT), seal.size)


def leather_ramp(book_png, count):
    """The lightest cover leather tones (hue of the main color of the book icon), `count` of them by brightness."""
    img = Image.open(book_png).convert("RGBA")
    cnt = Counter(c[:3] for c in img.get_flattened_data() if c[3])
    h0 = hsv(cnt.most_common(1)[0][0])[0]
    leather = sorted({c for c in cnt if abs(hsv(c)[0] - h0) < 0.04 and hsv(c)[1] > 0.3}, key=lambda c: hsv(c)[2])
    upper = leather[len(leather) // 3:]
    return [upper[round(k * (len(upper) - 1) / (count - 1))] for k in range(count)]


def scrolls():
    src = Image.open(ROOT / "Private" / "Scrolls" / "Scroll.png").convert("RGBA")
    reds = sorted({c[:3] for c in src.get_flattened_data() if c[3] and c[0] > 150 and c[1] < 60}, key=sum)
    out_dir = ROOT / "Items" / "Scrolls"
    out_dir.mkdir(exist_ok=True)
    for i, book in ([] if ONLY_V else enumerate(BOOKS)):
        ramp = leather_ramp(ROOT / "Spellbooks" / f"Tier{i + 1}" / f"{book}Spellbook.png", len(reds))
        lift = SCROLL_LIFT[i]
        mapping = {r: rgb(hsv(c)[0], hsv(c)[1], hsv(c)[2] * lift) for r, c in zip(reds, ramp)}
        img = src.copy()
        for y in range(img.height):
            for x in range(img.width):
                c = img.getpixel((x, y))
                if c[3] and c[:3] in mapping:
                    img.putpixel((x, y), mapping[c[:3]] + (255,))
        img = img.resize((img.width * 2, img.height * 2), Image.NEAREST)   # x2 in game, like the book icons
        dst = out_dir / f"ScrollTier{i + 1}.png"
        img.save(dst)
        print(dst.relative_to(ROOT), img.size)
    # tier V: light pearl ribbon
    red = set(reds)
    # deeper shadows, narrower stripes, near-white highlights
    img = pearl_recolor(src.copy(), lambda c: c[:3] in red, scale=3.0, low=0.4, pal=PEARL_DEEP)
    img = img.resize((img.width * 2, img.height * 2), Image.NEAREST)
    dst = out_dir / "ScrollTier5.png"
    img.save(dst)
    print(dst.relative_to(ROOT), img.size)


# Per-tier tweaks to the spread leather: (saturation factor, brightness factor). Keeps the spectral tier from going neon.
SPREAD_TUNE = {4: (0.7, 0.4 / 0.6)}


def leather_stats(book_png):
    """Hue of the cover main color and the average saturation and brightness of its leather."""
    img = Image.open(book_png).convert("RGBA")
    cnt = Counter(c[:3] for c in img.get_flattened_data() if c[3])
    h0 = hsv(cnt.most_common(1)[0][0])[0]
    leather = [(c, n) for c, n in cnt.items() if abs(hsv(c)[0] - h0) < 0.04 and hsv(c)[1] > 0.3]
    total = sum(n for _, n in leather)
    return h0, sum(hsv(c)[1] * n for c, n in leather) / total, sum(hsv(c)[2] * n for c, n in leather) / total


def spreads():
    src = Image.open(ROOT / "Assets" / "UI" / "Book" / "Spread.png").convert("RGBA")
    book = lambda i: ROOT / "Spellbooks" / f"Tier{i + 1}" / f"{BOOKS[i]}Spellbook.png"
    _, s0, v0 = leather_stats(book(0))
    for i in ([] if ONLY_V else range(1, len(BOOKS))):
        hue, s1, v1 = leather_stats(book(i))
        ks, kv = SPREAD_TUNE.get(i + 1, (1.0, 1.0))
        img = src.copy()
        px = img.load()
        for y in range(img.height):
            for x in range(img.width):
                c = px[x, y]
                if not c[3]:
                    continue
                h, s, v = hsv(c)
                if h < 0.1 and v < 0.6:   # leather is red-brown and not light (paper and gold are yellow and light)
                    px[x, y] = rgb(hue, s * s1 / s0 * ks, v * v1 / v0 * kv) + (c[3],)
        dst = ROOT / "Assets" / "UI" / "Book" / f"Spread_Tier{i + 1}.png"
        img.save(dst)
        print(dst.relative_to(ROOT), img.size)
    # tier V: pearl leather, larger waves because the spread is big, deeper shadows
    is_leather = lambda c: hsv(c)[0] < 0.1 and hsv(c)[2] < 0.6
    img = pearl_recolor(src.copy(), is_leather, scale=40.0, low=0.25, by_value=True, top=0.75)
    dst = ROOT / "Assets" / "UI" / "Book" / "Spread_Tier5.png"
    img.save(dst)
    print(dst.relative_to(ROOT), img.size)


def spread_grade():
    """Measure the leather color grade of tiers 2-4 directly from Spread.png and Spread_Tier2..4.png."""
    src = Image.open(ROOT / "Assets" / "UI" / "Book" / "Spread.png").convert("RGBA")
    spx = src.load()
    mask = [(x, y) for y in range(src.height) for x in range(src.width)
            if spx[x, y][3] and hsv(spx[x, y])[0] < 0.1 and hsv(spx[x, y])[2] < 0.6]
    s0 = sum(hsv(spx[x, y])[1] for x, y in mask) / len(mask)
    v0 = sum(hsv(spx[x, y])[2] for x, y in mask) / len(mask)
    out = []
    for tier in (2, 3, 4):
        im = Image.open(ROOT / "Assets" / "UI" / "Book" / f"Spread_Tier{tier}.png").convert("RGBA")
        px = im.load()
        hs = [hsv(px[x, y]) for x, y in mask]
        h = math.atan2(sum(math.sin(a[0] * math.tau) for a in hs),
                       sum(math.cos(a[0] * math.tau) for a in hs)) / math.tau % 1.0
        s = sum(a[1] for a in hs) / len(hs)
        v = sum(a[2] for a in hs) / len(hs)
        out.append((tier, h, s / s0, v / v0))
    return out


def wheel():
    """Spell wheel (Assets/UI/Wheel): recolor the leather to the book tier color, as for Spread_Tier2..5.png."""
    wdir = ROOT / "Assets" / "UI" / "Wheel"
    grades = [] if ONLY_V else spread_grade()
    is_leather = lambda c: hsv(c)[0] < 0.1 and hsv(c)[2] < 0.6
    for name in ("Slot", "Slot_Hover", "Slot_Active", "Center", "Plate"):
        src_path = wdir / f"{name}.png"
        if not src_path.exists():
            continue
        src = Image.open(src_path).convert("RGBA")
        for tier, hue, ks, kv in grades:
            img = src.copy()
            px = img.load()
            for y in range(img.height):
                for x in range(img.width):
                    c = px[x, y]
                    if not c[3]:
                        continue
                    h, s, v = hsv(c)
                    if h < 0.1 and v < 0.6:
                        px[x, y] = rgb(hue, s * ks, v * kv) + (c[3],)
            dst = wdir / f"{name}_Tier{tier}.png"
            img.save(dst)
            print(dst.relative_to(ROOT), img.size)
        img = pearl_recolor(src.copy(), is_leather, scale=12.0, low=0.25, by_value=True, top=0.75)
        dst = wdir / f"{name}_Tier5.png"
        img.save(dst)
        print(dst.relative_to(ROOT), img.size)


def tabs():
    """Editor tabs (spell pages 1-10, effect filters) in Assets/UI/Book: leather recolored like the wheel -> <name>_Tier<N>.png."""
    bdir = ROOT / "Assets" / "UI" / "Book"
    grades = [] if ONLY_V else spread_grade()
    is_leather = lambda c: hsv(c)[0] < 0.1 and hsv(c)[2] < 0.6
    for name in ("Tab", "Tab_Hover", "Tab_Current", "Tab_Locked", "FilterTab", "FilterTab_Current"):
        src_path = bdir / f"{name}.png"
        if not src_path.exists():
            continue
        src = Image.open(src_path).convert("RGBA")
        for tier, hue, ks, kv in grades:
            img = src.copy()
            px = img.load()
            for y in range(img.height):
                for x in range(img.width):
                    c = px[x, y]
                    if c[3] and is_leather(c):
                        h, s, v = hsv(c)
                        px[x, y] = rgb(hue, s * ks, v * kv) + (c[3],)
            img.save(bdir / f"{name}_Tier{tier}.png")
        pearl_recolor(src.copy(), is_leather, scale=12.0, low=0.25, by_value=True, top=0.75).save(bdir / f"{name}_Tier5.png")
        print(name, "tiers 2-5")


ROMANS = ["I", "II", "III", "IV", "V"]


def blanks():
    """Blank glyphs: tier slot background + grey Rim_Empty -> Items/Forge/BlankGlyph<roman numeral>.png."""
    ui = ROOT / "Assets" / "UI" / "Book"
    rim = Image.open(ui / "Rim_Empty.png").convert("RGBA")
    for i, roman in enumerate(ROMANS):
        img = Image.open(ui / f"SlotBg_Tier{i + 1}.png").convert("RGBA")
        img.alpha_composite(rim)
        dst = ROOT / "Items" / "Forge" / f"BlankGlyph{roman}.png"
        img.save(dst)
        print(dst.relative_to(ROOT), img.size)

if __name__ == "__main__":
    what = sys.argv[1] if len(sys.argv) > 1 else "all"
    if what == "tier5":
        ONLY_V = True
        what = "all"
    if what in ("all", "seals"):
        seals()
    if what in ("all", "scrolls"):
        scrolls()
    if what in ("all", "spreads"):
        spreads()
    if what in ("all", "wheel"):
        wheel()
    if what in ("all", "blanks"):
        blanks()
    if what in ("all", "tabs"):
        tabs()
