# Developer guide

This guide explains how Arcane Syntax is built, for anyone who wants to read the code, fix a bug or add a glyph. It
describes the code as it is today. For the rules of the game from the player's side, open the handbook in game (the
"?" tab of any spell book).

## Contents
1. [Overview](overview.md): folders, what may use what, naming.
2. [Spells](spells.md): how a chain of glyphs becomes a cast, and what happens when it hits.
3. [Glyphs](glyphs.md): what a glyph declares, and a step by step recipe for a new one.
4. [Visuals](visuals.md): particles, shaders, ribbons and the drawing layers.
5. [Interface](ui.md): the book editor, the handbook and the selection wheel.
6. [Multiplayer](multiplayer.md): where each part of a spell runs and how state reaches other players.
7. [Pitfalls](pitfalls.md): tModLoader and Terraria traps the project has already run into.

New to the code? Read the overview and the spells page first. Everything else builds on them.

## Building
The mod targets tModLoader 1.4.4.

1. Clone the repository into `Documents/My Games/Terraria/tModLoader/ModSources/ArcaneSyntax`. The folder name must
   match the mod name.
2. Start tModLoader, open Workshop, then Develop Mods, and press Build for Arcane Syntax. From a terminal,
   `dotnet build` in the mod folder does the same once tModLoader has been run at least once (it sets up the
   reference files).
3. While tModLoader is running, `dotnet build` still compiles the code but cannot write the `.tmod` file and reports
   TML003. Look for `error CS` lines to know whether the code itself compiles.

Shaders are committed twice: the `.fx` source and the compiled `.xnb` that the game loads. A normal build needs no
shader compiler. After editing a shader, run `python tools/fx2xnb.py <Name>`. On Windows it needs `fxc.exe` from the Windows SDK. On Linux it runs
`tools/d3dcompile.py` under Wine with a Windows Python and Microsoft's `d3dcompiler_47.dll` (the compiler inside fxc, same
output); the script's docstring lists where they go.

## Tools
Python scripts in `tools/` (they need Pillow where they write images):

| Script | What it does |
|---|---|
| `fx2xnb.py` | Compiles shaders in `Assets/FX/Shaders` into `.xnb`. |
| `d3dcompile.py` | Used by `fx2xnb.py` on Linux: compiles one shader with `d3dcompiler_47.dll` under Wine. |
| `glyph_matrix.py` | Reads every glyph class and prints an audit of inconsistent glyphs. It also writes a full table of what each glyph accepts and does to `docs/GLYPH_MATRIX.md`. Run it after changing glyphs. |
| `bake_glyph_items.py` | Builds the inventory icon of every glyph item (tier background, frame, glyph art). Run it after new or redrawn glyph art. |
| `bake_tier_items.py` | Recolours art that differs only by book tier (book seals, scrolls, the editor spread). |
| `make_ink_pixels.py`, `make_noise.py` | Generate the textures used by the particle and trail shaders. |

## Developer commands
The mod has chat commands for testing (`/as help` lists them): god mode, giving books and glyphs, spawning test
dummies, a gallery that fires every form at a dummy, and so on. They are off by default. Turn them on in Mod
Configuration, Arcane Syntax, Developer. The setting is server side, so in multiplayer the host decides, and the server
checks it again for everything a client asks it to do.
