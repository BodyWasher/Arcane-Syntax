"""Glyph matrix and audit: reads every glyph class and prints what each glyph really does, then flags inconsistencies.

Why: with ~85 glyphs and 10 slots the combinations cannot be checked by hand (80^10 ≈ 10^19). The rules have to be
checked instead, and this tool checks them against the code:

    python tools/glyph_matrix.py            # writes docs/GLYPH_MATRIX.md, prints the audit
    python tools/glyph_matrix.py --json     # also writes tools/out/glyphs.json (for other tools / pages)

For each glyph it collects (from the C# source, following base classes inside the mod):
kind, tier, mana, weight, source, family (see FAMILIES below), declared targets, which On* handlers exist,
accepted augments, which `stats.X` fields the code reads, repeats, damage ladder, once-per-spell key, RU/EN names.

Audit flags (the "rules, not combinations" check):
  DEAD   — the glyph accepts an augment but never reads it (the player pays mana for nothing, silently).
  LOST   — the code reads an augment the glyph does not accept (unreachable branch).
  NOHAND — a declared target has no handler (the effect silently does nothing there).
  HIDDEN — a handler exists for a target that is not declared (unreachable code, or a target to open).
  CHECK  — like DEAD, but the glyph hands `stats` to another object (projectile, helper): read that code.
  NOFAM  — an effect without a family: decide what each augment means for it.
It is a regex reader, not a compiler: it understands the code style of this mod, nothing more.
"""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT_MD = ROOT / "docs" / "GLYPH_MATRIX.md"
OUT_JSON = ROOT / "tools" / "out" / "glyphs.json"

AUG = ["Power", "Split", "Pierce", "Radius", "Duration", "Bounce", "Chain", "Homing", "Speed", "Phase",
       "RadiusII", "Shatter", "PierceII", "SpeedII", "PowerII", "SplitII", "Ricochet"]
AUG_BIT = {"Power": 0, "Split": 1, "Pierce": 2, "Radius": 3, "Duration": 4, "Bounce": 5, "Chain": 7, "Homing": 8,
           "Speed": 9, "Phase": 10, "RadiusII": 12, "Shatter": 14, "PierceII": 16, "SpeedII": 17, "PowerII": 18, "SplitII": 19, "Ricochet": 21}
AUG_RU = {"Power": "Усиление", "Split": "Разделение", "Pierce": "Пробивание", "Radius": "Радиус", "Duration": "Продление",
          "Bounce": "Отскок", "Chain": "Молния", "Homing": "Преследование", "Speed": "Ускорение", "Phase": "Сквозь стены",
          "Shatter": "Осколочность"}
TARGET_BIT = {"Creature": 0, "Tile": 1, "Point": 2, "Self": 3, "Ally": 4}
HANDLER_FOR = {"Creature": "OnNPC", "Tile": "OnTile", "Point": "OnPoint", "Self": "OnPlayer", "Ally": "OnPlayer"}
FLYING = ["Split", "Pierce", "Radius", "Bounce", "Homing", "Speed", "Phase", "Shatter", "Ricochet"]

# Effect families. The engine does not know them yet: this is the design under review.
FAMILIES = {
    "strike": ["HarmEffect", "ExplosionEffect", "CrushEffect", "RetributionEffect", "StarfallEffect", "BloodPriceEffect"],
    "affliction": ["IgniteEffect", "FrostIgniteEffect", "PoisonEffect", "VenomEffect", "BleedEffect", "BlightEffect",
                   "ShadowflameEffect", "BetsysCurseEffect"],
    "control": ["PlummetEffect", "PushEffect", "LaunchEffect", "ChillEffect", "SnareEffect", "HoneyEffect", "FeatherfallEffect"],
    "blessing": ["BeetleEffect", "ShadowDodgeEffect", "BarrierEffect", "HealEffect", "HealIIEffect", "HealIIIEffect", "LightEffect", "IlluminateEffect", "EnduranceEffect",
                 "RageEffect", "WrathEffect", "MagicPowerEffect", "LifeforceEffect", "ThornsEffect", "InvisibilityEffect"],
    "mark": ["VampirismEffect", "SiphonEffect", "GreedEffect"],
    "terrain": ["DigEffect", "DigIIEffect", "DigIIIEffect", "DigIVEffect", "FellEffect", "WaterEffect", "LavaEffect",
                "EvaporateEffect", "IceEffect", "TorchEffect", "RopeEffect", "MagicPlatformEffect", "GrowthEffect",
                "CorruptionEffect", "CrimsonEffect", "HallowEffect", "PurificationEffect", "MushroomEffect"],
    "travel": ["BlinkEffect", "RecallEffect", "PiggyBankEffect", "GenderChangeEffect", "RewindEffect", "SwapEffect", "BeaconEffect", "PylonEffect",
               "WormholeEffect", "GatherEffect", "SundialEffect"],
    "summon": ["BeesEffect"],
    "spread": ["ContagionEffect"],
    "flow": ["DelayEffect", "DelayIIEffect", "EchoEffect"],
}
FAMILY_OF = {c: f for f, cs in FAMILIES.items() for c in cs}
# Family base classes that already exist in code (Core/Glyphs/Families, FlowEffect): their glyphs are "done".
FAMILY_BASE = {"HealingEffect": "blessing", "PotionBuffEffect": "blessing", "MarkEffect": "mark", "StrikeEffect": "strike", "AfflictionEffect": "affliction", "TerrainEffect": "terrain", "ControlEffect": "control", "FlowEffect": "flow"}

# Defaults of the core base classes (Core/Glyphs) — the values a glyph has when it does not override them.
CORE_DEFAULTS = {
    "Glyph": {"Tier": "1", "CastWeight": "1", "Source": "Crafted", "AcceptedAugments": "AugmentStat.None"},
    "EffectGlyph": {"MaxRepeats": "1", "DealsDamage": "false"},
    "FormGlyph": {"UseTime": "20"},
    "AugmentGlyph": {},
    "FlowEffect": {"Targets": "SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point | SpellTarget.Self | SpellTarget.Ally"},
}
CORE_PARENT = {"EffectGlyph": "Glyph", "FormGlyph": "Glyph", "AugmentGlyph": "Glyph", "FlowEffect": "EffectGlyph"}

PROP_RE = re.compile(r"public (?:sealed )?override [\w<>\[\]]+ (\w+) =>\s*(.+?);", re.S)
CLASS_RE = re.compile(r"public (abstract )?class (\w+)\s*:\s*(\w+)")
HANDLER_RE = re.compile(r"override void (OnNPC|OnTile|OnPoint|OnPlayer)\(")
STATS_RE = re.compile(r"\b(?:stats|s)\.(\w+)|Stats\.(\w+)")


def flags(expr, table, extra=None):
    """Evaluate `AugmentStat.A | AugmentStat.B & ~(...)` into a set of names."""
    if expr is None:
        return set()
    e = expr.replace("SpellBolt.FlyingAugments", "(" + " | ".join("AugmentStat." + a for a in FLYING) + ")")
    for k, v in (extra or {}).items():
        e = e.replace(k, v)
    e = re.sub(r"(?:AugmentStat|SpellTarget)\.(\w+)", lambda m: str(1 << table[m.group(1)]) if m.group(1) in table else "0", e)
    if not re.fullmatch(r"[\d\s|&~()]+", e):
        return {"?" + expr.strip()}
    value = eval(e)  # only digits and bit operators reach here
    return {name for name, bit in table.items() if value & (1 << bit)}


def load_names(lang):
    text = (ROOT / "Localization" / f"{lang}_Mods.ArcaneSyntax.hjson").read_text(encoding="utf-8")
    names = {}
    for m in re.finditer(r"\n\t(\w+): \{\n\t\tDisplayName: ([^\n]+)", text):
        names[m.group(1)] = m.group(2).strip()
    return names


def read_classes():
    classes = {}
    paths = sorted((ROOT / "Glyphs").rglob("*.cs")) + sorted((ROOT / "Core" / "Glyphs" / "Families").rglob("*.cs"))
    for path in paths:
        src = path.read_text(encoding="utf-8")
        for m in CLASS_RE.finditer(src):
            abstract, name, base = m.groups()
            # the class body: from this match to the next top-level class or the end of file
            nxt = CLASS_RE.search(src, m.end())
            body = src[m.start(): nxt.start() if nxt else len(src)]
            props = {k: v.strip() for k, v in PROP_RE.findall(body)}
            classes[name] = {
                "name": name, "base": base, "abstract": bool(abstract), "path": path.relative_to(ROOT).as_posix(),
                "props": props, "handlers": set(HANDLER_RE.findall(body)),
                "reads": {a or b for a, b in STATS_RE.findall(body)}
                         | ({"Power"} if "MagicDamage(" in body else set()),
                # MagicDamage applies the effect's own Split / Radius / Homing cost (SpreadPenalty) when accepted
                "spread": "MagicDamage(" in body,
                # stats handed to another object (a projectile, a helper): reads cannot be seen from here
                "passes": bool(re.search(r"[(,]\s*stats\s*[,)]", body.replace("MagicDamage(", "MD("))
                               and re.search(r"[(,]\s*stats\s*[,)]", re.sub(r"MagicDamage\([^;]*", "", body))),
                "summary": " ".join(re.findall(r"/// ?(.*)", body.split("public", 1)[0] if False else body)[:6]),
            }
    return classes


def inherit(props, key, value):
    """Keep the child's value; a child written as `base.Key | …` gets the parent's value spliced in."""
    if key not in props:
        props[key] = value
    elif f"base.{key}" in props[key]:
        props[key] = props[key].replace(f"base.{key}", "(" + value + ")")


def resolve(name, classes):
    """Properties, handlers and reads of a class merged with its bases (mod classes first, then core defaults)."""
    props, handlers, reads, chain, passes, spread = {}, set(), set(), [], False, False
    own = set()   # reads in the mod's own glyph classes, not in a family base (Core): a family reads every augment
    cur = name
    while cur in classes:
        c = classes[cur]
        chain.append(cur)
        for k, v in c["props"].items():
            inherit(props, k, v)
        handlers |= c["handlers"]
        reads |= c["reads"]
        if not c["path"].startswith("Core/"):
            own |= c["reads"]
        passes |= c["passes"]
        spread |= c["spread"]
        cur = c["base"]
    while cur in CORE_DEFAULTS:
        chain.append(cur)
        for k, v in CORE_DEFAULTS[cur].items():
            inherit(props, k, v)
        cur = CORE_PARENT.get(cur)
    if spread:
        accepted = flags(props.get("AcceptedAugments"), AUG_BIT)
        reads |= accepted & {"Split", "Radius", "Homing"}
    return props, handlers, reads, chain, passes, own


def kind_of(chain):
    for k in ("FormGlyph", "AugmentGlyph", "EffectGlyph"):
        if k in chain:
            return {"FormGlyph": "form", "AugmentGlyph": "augment", "EffectGlyph": "effect"}[k]
    return None


def build():
    classes = read_classes()
    en, ru = load_names("en-US"), load_names("ru-RU")
    glyphs = []
    for name, c in classes.items():
        if c["abstract"]:
            continue
        props, handlers, reads, chain, passes, own = resolve(name, classes)
        kind = kind_of(chain)
        if kind is None:
            continue
        g = {
            "class": name, "kind": kind, "path": c["path"], "en": en.get(name, name), "ru": ru.get(name, name),
            "tier": int(re.sub(r"\D", "", props.get("Tier", "1")) or 1),
            "mana": props.get("ManaCost", "?"), "weight": props.get("CastWeight", "1"),
            "source": props.get("Source", "Crafted").replace("GlyphSource.", ""),
            "repeats": props.get("MaxRepeats", "1").replace("GlyphStats.MaxRepeats", "3"), "damage": props.get("DealsDamage", "false") == "true",
            "once": props.get("OncePerSpell", "").strip('"') or None,
            "accepts": sorted(flags(props.get("AcceptedAugments"), AUG_BIT)),
            "reads": sorted(r for r in reads if r in AUG_BIT),
            "ownReads": sorted(r for r in own if r in AUG_BIT),
            "family": (next((FAMILY_BASE[b] for b in chain if b in FAMILY_BASE), None) or FAMILY_OF.get(name)) if kind == "effect" else None,
            "familyBase": any(b in FAMILY_BASE for b in chain),
            "passes": passes,
        }
        if kind == "effect":
            g["targets"] = sorted(flags(props.get("Targets"), TARGET_BIT))
            g["handlers"] = sorted(handlers)
        if kind == "form":
            g["produces"] = sorted(flags(props.get("Produces"), TARGET_BIT))
            g["usetime"] = props.get("UseTime", "20")
        if kind == "augment":
            g["stat"] = props.get("Stat", "").replace("AugmentStat.", "")
        g["flags"] = audit(g)
        glyphs.append(g)
    order = {"form": 0, "effect": 1, "augment": 2}
    glyphs.sort(key=lambda g: (order[g["kind"]], g.get("family") or "", g["tier"], g["class"]))
    return glyphs


def audit(g):
    out = []
    if g["kind"] != "effect":
        return out
    accepts, reads = set(g["accepts"]), set(g["reads"])
    # Lightning is handled by the engine for every creature effect; RadiusII etc. arrive as Radius / Pierce / Speed
    for a in sorted(accepts - reads - {"Chain"}):
        out.append(f"{'CHECK' if g['passes'] else 'DEAD'} {a}")
    for r in sorted(set(g["ownReads"]) - accepts - {"Chain", "Repeat"}):
        out.append(f"LOST {r}")
    handlers = set(g["handlers"])
    if "FlowEffect" not in g["path"] and g["family"] != "flow":
        for t in g["targets"]:
            if HANDLER_FOR[t] not in handlers:
                out.append(f"NOHAND {t}")
        declared = {HANDLER_FOR[t] for t in g["targets"]}
        for h in sorted(handlers - declared):
            out.append(f"HIDDEN {h}")
    if not g["family"]:
        out.append("NOFAM")
    return out


def tick(ok):
    return "✔" if ok else "·"


def write_md(glyphs):
    lines = [
        "# Glyph matrix (generated)",
        "",
        "Generated by `python tools/glyph_matrix.py` from the C# source — **do not edit by hand**, rerun the tool.",
        "Targets: C creature, P player (self or ally), T tile, Pt point.",
        "Flags: DEAD — accepted augment never read; LOST — read but not accepted; NOHAND — target without a handler;",
        "HIDDEN — handler for an undeclared target; CHECK — `stats` handed to another object; NOFAM — effect without a family.",
        "",
        "## Effects",
        "",
        "| Family | Glyph (RU) | T | Mana | W | C | P | T | Pt | Accepts | Reads | Rep | Flags |",
        "|---|---|---|---|---|---|---|---|---|---|---|---|---|",
    ]
    for g in glyphs:
        if g["kind"] != "effect":
            continue
        t = set(g["targets"])
        lines.append("| {fam} | {en} ({ru}) | {tier} | {mana} | {w} | {c} | {p} | {tl} | {pt} | {acc} | {rd} | {rep}{dmg} | {fl} |".format(
            fam=g["family"] or "?", en=g["en"], ru=g["ru"], tier=g["tier"], mana=g["mana"], w=g["weight"],
            c=tick("Creature" in t), p=tick(bool(t & {"Self", "Ally"})), tl=tick("Tile" in t), pt=tick("Point" in t),
            acc=", ".join(g["accepts"]) or "—", rd=", ".join(g["reads"]) or "—",
            rep=g["repeats"], dmg=" L" if g["damage"] else "", fl=", ".join(g["flags"]) or ""))
    lines += ["", "L — on the shared damage ladder.", "", "## Forms", "",
              "| Glyph (RU) | T | Mana | Use | W | Produces | Accepts |", "|---|---|---|---|---|---|---|"]
    for g in glyphs:
        if g["kind"] == "form":
            lines.append(f"| {g['en']} ({g['ru']}) | {g['tier']} | {g['mana']} | {g['usetime']} | {g['weight']} | "
                         f"{', '.join(g['produces'])} | {', '.join(g['accepts']) or '—'} |")
    lines += ["", "## Augments", "", "| Glyph (RU) | T | Mana | W | Stat |", "|---|---|---|---|---|"]
    for g in glyphs:
        if g["kind"] == "augment":
            lines.append(f"| {g['en']} ({g['ru']}) | {g['tier']} | {g['mana']} | {g['weight']} | {g['stat']} |")
    OUT_MD.write_text("\n".join(lines) + "\n", encoding="utf-8")


def main():
    glyphs = build()
    write_md(glyphs)
    if "--json" in sys.argv:
        OUT_JSON.parent.mkdir(parents=True, exist_ok=True)
        OUT_JSON.write_text(json.dumps(glyphs, ensure_ascii=False, indent=1), encoding="utf-8")
    kinds = {k: sum(1 for g in glyphs if g["kind"] == k) for k in ("form", "effect", "augment")}
    print(f"glyphs: {len(glyphs)} ({kinds['form']} forms, {kinds['effect']} effects, {kinds['augment']} augments)")
    flagged = [g for g in glyphs if g["flags"]]
    for g in flagged:
        print(f"  {g['class']:<22} {', '.join(g['flags'])}")
    print(f"flagged: {len(flagged)}; written {OUT_MD.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
