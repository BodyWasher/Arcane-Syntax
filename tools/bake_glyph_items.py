"""Bakes glyph item icons: tier background + kind rim + glyph art -> Glyphs/**/<Class>_Item.png (22x22).

The book draws the frame in code over the glyph art. A glyph item has no such drawing in item search, in the world,
on the cursor or in other mods' windows, where Terraria only uses the texture. So the item texture is a finished
image with the frame included. Run it after every new or redrawn glyph art file and after changing the frames:

    python tools/bake_glyph_items.py
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
FRAMES = ROOT / "Assets" / "UI" / "Book"
RIM_BY_FOLDER = {"Forms": "Rim_Form", "Effects": "Rim_Effect", "Augments": "Rim_Augment"}


def frame_for(parts):
    """Tier background (SlotBg_Tier<N>) plus kind rim (Rim_*), as the book draws it."""
    kind = next((p for p in parts if p in RIM_BY_FOLDER), None)
    if kind is None:
        return None
    tier = next((p[4:] for p in parts if p.startswith("Tier")), None)
    bg = FRAMES / f"SlotBg_Tier{tier}.png"
    rim = FRAMES / f"{RIM_BY_FOLDER[kind]}.png"
    if tier and bg.exists() and rim.exists():
        return Image.alpha_composite(Image.open(bg).convert("RGBA"), Image.open(rim).convert("RGBA"))
    return None


def main() -> None:
    baked = 0
    for essence in sorted((ROOT / "Glyphs").rglob("*.png")):
        if essence.stem.endswith("_Item"):
            continue
        # Glyphs/Tier<N>/<Forms|Effects|Augments>/...: the glyph kind comes from the folder name
        parts = essence.relative_to(ROOT / "Glyphs").parts
        frame = frame_for(parts)
        if frame is None:
            print(f"skip {essence}: not in a Forms/Effects/Augments folder")
            continue
        art = Image.open(essence).convert("RGBA")
        if art.size != frame.size:
            print(f"skip {essence}: size {art.size}, expected {frame.size}")
            continue
        out = essence.with_name(essence.stem + "_Item.png")
        Image.alpha_composite(frame, art).save(out)
        baked += 1
        print(f"{out.relative_to(ROOT)}")
    print(f"done: {baked}")


if __name__ == "__main__":
    main()
