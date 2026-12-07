<p align="center"><img src="icon.png" width="80" alt="Arcane Syntax icon"></p>

# Arcane Syntax

A [tModLoader](https://github.com/tModLoader/tModLoader) mod for Terraria: build your own spells from glyphs.

A spell is a short chain of glyphs. The first one, the **form**, decides how the spell travels: a projectile, a touch
at the cursor, a laser, a falling meteor, a homing spirit. The **effects** after it decide what happens on impact:
damage, fire, frost, digging, healing, a teleport. **Augments** change the glyph to their left: split a projectile in
two, widen an explosion, make a bolt pierce or bounce. Almost any combination is allowed, and every choice has a price
in mana, damage or casting speed.

## Features
- 168 glyphs: forms, effects and augments that combine freely.
- Five spellbooks, from the start of the game to after the Moon Lord. Each one fits longer chains and hits harder.
- Glyphs are learned by crafting them at the Scribe's Desk or found in chests and dropped by enemies.
- Spell scrolls: write a spell onto paper and hand it to a friend. Anyone can cast a scroll.
- Book Seals from bosses that make your book stronger.
- A built-in handbook in every book that explains each glyph with an example.
- Multiplayer.
- English and Russian.

## Getting started
A new character starts with the Novice Spellbook and two ready spells.

| Input | Action |
|---|---|
| Left click | Cast the selected spell |
| Right click on the book, or `X` | Open the spell editor and the handbook ("?" tab) |
| Hold `V` | Spell wheel: pick a spell around the cursor |
| Right click on the Scribe's Desk | Write spell scrolls |

To learn more glyphs, craft a Scribe's Desk (20 Stone, 10 Wood and 2 Fallen Stars at a Work Bench).

## Install
Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3847899963) or find
**Arcane Syntax** in tModLoader's Mod Browser.

To build from source, clone this repository into tModLoader's `ModSources` folder under the name `ArcaneSyntax` (the
folder name must match the mod name), then build it from tModLoader's Develop Mods menu:

```
cd "Documents/My Games/Terraria/tModLoader/ModSources"
git clone https://github.com/BodyWasher/Arcane-Syntax ArcaneSyntax
```

The [developer guide](docs/guide/README.md) explains how the code is
organised and how to add a glyph.

## Bugs and ideas
Found a bug, a strange interaction or something unbalanced? [Open an issue](https://github.com/BodyWasher/Arcane-Syntax/issues). Say which spell you cast (the glyphs in
order) and, if you can, attach the client log: `tModLoader-Logs/client.log` in tModLoader's install folder (on
Steam: right click tModLoader, Manage, Browse local files).

## License
- Code: [MIT No Attribution](LICENSE). Use it however you like, no credit needed.
- Art: [CC BY 4.0](LICENSE-ART). Use and adapt it freely, with credit to the author.
- The Press Start 2P font keeps its own [SIL Open Font License](Assets/Fonts/PressStart2P_OFL.txt).

## Credits
- **Design, balance, art, testing** — bodywasher. Every sprite is hand-drawn; no AI-generated art is used.
- **Code** — written with an AI coding assistant, directed and play-tested by the author: every mechanic, number
  and visual was decided, reviewed and tested in game by hand.
- Inspired by [Ars Nouveau](https://www.curseforge.com/minecraft/mc-mods/ars-nouveau). No code or assets were
  taken from it.
