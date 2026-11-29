# Overview

Arcane Syntax lets the player build spells from glyphs. A glyph is a small class with one job. The spell engine knows
how to run a chain of glyphs but has no idea which glyphs exist. This split is the main idea of the code base: a new
glyph is a new file, and nothing else needs to change.

## Folders

| Folder | Contents |
|---|---|
| `ArcaneSyntax.cs` | The mod class. Loading and the network entry point, nothing about spells. |
| `Core/Glyphs` | Base classes for glyphs (`Glyph`, `FormGlyph`, `EffectGlyph`, `AugmentGlyph`), augment stats, the glyph registry, flow effects (Delay, Echo). |
| `Core/Glyphs/Families` | Base classes for groups of effects that behave alike: strikes, afflictions, control, healing, marks. |
| `Core/Spells` | A spell as data, the chain rules, the compiled spell, the cast and the hit. |
| `Core/Status` | States that live on creatures and players: slows, damage over time, bleeding, marks, reactions between states. |
| `Core/Visuals` | Shared drawing code: particles, glows, ribbons, rings, screen effects, the pixel layer. |
| `Core/Net` | Multiplayer: the packet channel, mirrored visuals, direct NPC changes, the book swing. |
| `Glyphs/Common` | Code shared by several glyphs: the bolt of flying forms, digging, where placed blocks go, a few effect families that need those. |
| `Glyphs/Tier1` to `Tier5` | The glyphs themselves, split into `Forms`, `Effects` and `Augments`. |
| `Spellbooks` | The five books. One shared item class does the casting; each tier only sets its limits and recipe. |
| `Items` | Glyph items (used to learn a glyph), book seals, scrolls, the Scribe's Desk and blank glyphs. |
| `Players` | What a character keeps: learned glyphs, spells per book tier, applied seals. |
| `UI` | The book editor, the handbook, the selection wheel, and the shared book drawing code. |
| `Dev` | Developer chat commands. Off unless the config enables them. |
| `Assets` | Shared art, the book font, shader sources and compiled shaders, the handbook data. |
| `Localization` | English and Russian texts. |
| `tools` | Python helpers for shaders, icons and the glyph audit. Not packed into the mod. |
| `docs` | Design documents and this guide. Not packed into the mod. |

A glyph lives in the folder of its tier and kind, for example `Glyphs/Tier2/Effects/BleedEffect.cs`. When a glyph has
its own projectile or state class, it gets a subfolder: `Glyphs/Tier2/Forms/Laser/` holds `LaserForm.cs` and
`LaserBeam.cs`. The folder is only for people. The tier the game uses is `Glyph.Tier`, and saves store glyphs by class
name, so moving a file to another folder breaks nothing.

## Who may use what

```
Glyphs ──► Core ◄── Players ◄── UI
              ▲          ▲
     Spellbooks, Items ──┘          Dev ──► everything
```

An arrow means "may reference". The rules behind the picture:

1. `Core` references no glyph, no UI and no player class. It finds glyphs through `GlyphRegistry`.
2. A glyph never references another concrete glyph. If two glyphs need the same code, it goes into `Glyphs/Common` or
   into `Core`.
3. `Items` may use `UI/Common` only for drawing (a glyph item looks like a book slot).
4. The UI changes nothing directly. It goes through `Players` and `Core`. It also does not know the book classes: a
   book reports itself to `SpellbookPlayer` (held book, best owned book), and a right click on a book leaves a request
   there that the UI picks up. The same pattern is used for the Scribe's Desk and for writing scrolls.
5. Saves and network messages refer to glyphs by their class name. Removing a glyph therefore never breaks a save; the
   missing glyph simply comes back as nothing.
6. One method checks a chain (`SpellRules.Check`) and one decides which glyphs are drawn grey as "does nothing here"
   (`SpellRules.DoesNothing`). The editor and the cast both call them, so they can never disagree.

## Declared by the glyph, read by the systems
Systems never keep lists of concrete glyphs. Whatever is special about a glyph is a property on the glyph itself: its
mana, weight, what it hits, which augments mean something to it, where it can be found, how it is crafted. The
[glyphs page](glyphs.md) lists these properties.

## Naming
- The namespace follows the folder: `ArcaneSyntax.Glyphs.Tier1.Effects`.
- A glyph class name ends with its kind: `HarmEffect`, `ProjectileForm`, `AmplifyAugment`. Without the suffix, names
  like `Projectile` collide with Terraria types.
- A folder must not share a name with a Terraria type (`Projectile`, `Item`, `NPC`). tModLoader refuses to load such a
  mod.
- Every `ModType` class name must be unique across the whole mod, nested classes included. Two nested classes both
  called `Loader` are enough to stop the mod from loading.
- Localization keys: `Mods.ArcaneSyntax.Glyphs.<ClassName>.DisplayName` and `.Description`.
