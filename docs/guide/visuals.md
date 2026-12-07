# Visuals

The mod draws almost everything itself. Vanilla dust is used only for small things such as smoke and blood. This page
describes the building blocks in `Core/Visuals` and where each one is drawn.

## Colour and material
Every spell has a colour and a material, both taken from its first effect that does something by itself:
`Glyph.InkColor` and `Glyph.InkStyle`. The material says what the light is made of. There are ten: Arcane, Fire,
Frost, Water, Nature, Blood, Shadow, Holy, Earth and Wind. Each material has its own trail shader (`Trail_<Material>.fx`)
and its own pattern for the ink pixels, so a fire spell and a frost spell of the same colour still look different.
Shared visual code always receives the colour and material from the cast (`cast.Spell.Ink`, `cast.Spell.Style`) and
never picks them itself.

## Particles

**`InkSparks`** is the main spark: a small spinning cross, additive and self-lit, that shrinks away. It has four
motions (Float, Fall, Burst, Drip). It keeps its own list instead of using vanilla dust, because vanilla starts
refusing new dust at random once half of its limit is used, and with many bolts on screen whole trails would vanish.

**`InkPixels`** is a swarm of single art pixels in the spell's material. A pixel has no colour of its own; it shows a
window into the material's pattern (`Assets/FX/InkPixelAtlas.png`), so a cloud of them reads as fire, frost or blood.
Three helpers cover most uses: `Burst` (outward from a point), `Shed` (falling off a moving edge) and `Gather` (drawn
in toward a target).

**`HealHearts`** spawns the heart sprites that rise from a healed target.

Both particle systems read the visual preset from `VisualsConfig`. "Weak" caps them, "Weakest" caps sparks harder and
turns ink pixels off. A new particle system should respect the same preset.

## Shapes
| Class | What it draws |
|---|---|
| `SoftGlow` | A soft round glow generated in code. The body of bolts and wisps that have no sprite. |
| `Strokes` | Crisp lines, elliptical rings and soft beams. |
| `Booms` | Force strokes for things that are thrown: a ring across the motion, streaks behind it, a hit on the ground. |
| `Ribbons` | A glowing textured ribbon along a list of points. Used for trails. |
| `GlowStrip` | A seamless additive strip along points with variable width (the Laser beam). |
| `InkSprite` | Tints a greyscale sprite with the spell colour, keeping light and dark parts apart. |
| `LightningArc` | The jagged arc of Lightning. It is a projectile, so every player sees it. |
| `FlameClouds` | Hot density clouds: puffs add into a half-size float buffer per colour, a composite shader shows the material's ink pattern through the surface. The Charge fireball's body. |
| `PearlInk` | The shifting pearl colour used by tier V. |
| `Easing` | Easing curves with the same names as the animation tools used to design them. |

## Shaders
Shader sources are in `Assets/FX/Shaders` and compile with `python tools/fx2xnb.py` (fx_2_0, pixel shader 3.0).
Only the `.xnb` is packed into the mod, so both files are committed.

- `Trail_<Material>.fx` are the material shaders for trails, built from shared parts in `Trail.fxh` and `TrailMain.fxh`.
  `InkMaterials` loads them and draws trail ribbons with them.
- `InkPixel_<Material>.fx` colour the ink pixels.
- `OrbitalBeam`, `OrbitalBolt`, `SingularityCore`, `SentenceBlade` belong to single effects.
- `Lens`, `HitFrame`, `ImpactFrame`, `WhiteFlash` are screen or silhouette effects.

## Where things are drawn
Terraria draws the world in a fixed order, and the mod hooks into it at a few points:

1. **Pixel layer** (`PixelLayer`). Smooth effects such as shaders, ribbons and large glows are drawn into a buffer at
   full size, averaged down to half size and laid over the world at double size without smoothing. The result matches
   the game's pixel art. A projectile opts in by implementing `IPixelated`; other code adds itself with
   `PixelLayer.AddSource`. The front slot is drawn before projectiles, the "over hero" slot after players. Lines thinner
   than about 2 px and glows smaller than about 6 px disappear in this layer, so draw those the normal way. Ink pixels
   are drawn here too, which keeps them on the art grid.
2. **After dust.** Sparks, force strokes and hearts are drawn right after vanilla dust.
3. **After projectiles.** Trail ribbons are drawn from `InkMaterials.AfterProjectiles`, with the sprite batch ended so
   they can use their own shader.

Screen effects (`ScreenFx` for kick, shake and zoom; `HitStop`; `ImpactFrame`; `Lenses`) affect only the local player's
view and are never sent to others.

## Rules that save time
- Everything should fade to zero on its own. A glow or ring that ends at a hard edge reads as a box.
- Parts that must line up go into the same pass. The pixel layer is rendered before the camera shake is applied, so a
  core inside the layer and its glow outside it drift apart while the screen shakes.
- Collections in projectile fields must be created in `AI` or on first use, never with a field initializer (see
  [pitfalls](pitfalls.md)).
- A new look that spawns particles from inside an effect is shown to other players automatically. See "Visuals" on the
  [multiplayer page](multiplayer.md) for when that is not wanted.
