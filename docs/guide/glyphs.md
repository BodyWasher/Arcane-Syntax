# Glyphs

A glyph is a `ModType` that tModLoader loads automatically. It registers itself in `GlyphRegistry`, and from then on the
editor, the handbook, the recipe system and the loot code find it on their own. This page lists what a glyph can
declare and walks through adding one.

Before adding a glyph to the game, go through the checklist at the end of this page. It covers the price, the weight
and the combinations that tend to break.

## What a glyph declares

Common to every glyph (`Core/Glyphs/Glyph.cs`):

| Member | Meaning |
|---|---|
| `Tier` | Glyph tier, 1 to 5. A book can place glyphs up to its own tier. |
| `BookTier` | The lowest book that can use it. Equal to `Tier` unless set. |
| `ManaCost` | Mana added to the spell. |
| `CastWeight` | How much the glyph slows the cast. 1 for almost everything. |
| `WeightIgnoresBook` | The book's free weight does not cover this glyph (healing). |
| `AcceptedAugments` | Augments that mean something here. Others are drawn grey and dropped from the compiled spell. Lightning is accepted automatically by every form and by every effect that targets creatures. |
| `MaxAugmentsPerStat` | How many of one augment may follow it (3 by default). |
| `OncePerSpell` | A key; two glyphs with the same key cannot share a chain. |
| `Source` | `Starter` (known from the start), `Crafted` (made at the Scribe's Desk) or `Found` (loot only). |
| `Essence(recipe)` | Ingredients of the glyph item, added to the blank glyph of its tier. |
| `Loot` | Where a found glyph lies: chest style and depth, or NPC drops. |
| `InkColor`, `InkStyle` | The colour and material a spell takes from its first effect. |
| `PlaceholderIcon` | A vanilla item shown as the icon until the glyph has art. |
| `LegacyNames` | Old class names, so saves keep working after a rename. |

Effects (`Core/Glyphs/EffectGlyph.cs`) add:

| Member | Meaning |
|---|---|
| `Targets` | What it acts on: creature, tile, point, the caster, allies. Other targets fizzle. |
| `OnNPC`, `OnTile`, `OnPoint`, `OnPlayer` | What happens on each kind of target. |
| `DealsDamage` | Puts the effect on the shared damage repeat ladder. |
| `Harmful`, `Shared` | Whether it hurts players (PvP rules apply), and whether a helpful effect also reaches allies around the caster. |
| `MaxRepeats` | How many times the effect may appear in one chain. |
| `Rapid`, `Digs` | Hints for forms that hit very often (Orbital Strike runs only light effects on its fast pulses). |
| `CatchesTile(tile)` | Lets flying bolts stop on a non-solid tile, the way Fell stops on tree trunks. |

Forms (`Core/Glyphs/FormGlyph.cs`) add:

| Member | Meaning |
|---|---|
| `Produces` | The kinds of target this form can hit. |
| `UseTime` | Base cast time in ticks. |
| `Cast(cast)` | Starts the spell: finds a target or spawns projectiles. |
| `CanCast(cast)` | Refuses the click, for example when the cursor is out of reach. |
| `CentersOnCaster` | The form acts around the caster, so Radius means "around me". |
| `IgnoresWeight`, `ClickOnly`, `CastIsFree`, `ScrollBurst`, `Ignores(effect)` | Special cases for held and click forms. |

Augments (`AugmentGlyph`, in `Glyph.cs`) declare only `Stat`, the counter they add to the glyph on their left. The glyph
then reads that counter from its `GlyphStats`. An augment contains no logic of its own; the meaning of "Radius" or
"Split" is decided by each glyph that accepts it.

## Adding an effect
The easiest new glyph is an effect that fits a family. As an example, here is a tier 2 effect that gives a creature
the vanilla Midas debuff (more coins on death):

```csharp
using ArcaneSyntax.Core.Glyphs.Families;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>Gild: the Midas debuff, the creature drops more coins.</summary>
	public class GildEffect : AfflictionEffect
	{
		public override int Tier => 2;
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.GoldCoin;
		public override Color InkColor => new(250, 210, 80);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.GoldBar, 5);

		protected override int Buff => BuffID.Midas;
		protected override int BaseSeconds => 10;
		protected override int SecondsPerExtend => 5;
	}
}
```

That is all the code. The family already handles creatures and players, Radius, Extend, Accelerate and the
multiplayer sync of the debuff. Then:

1. **Texts.** Add `GildEffect` under `Glyphs` in both files in `Localization/` with a `DisplayName` and a one-line
   `Description`. If you forget, tModLoader writes the keys into the files itself when the mod loads, with the class
   name as the display name and an empty description.
2. **Art.** Put the glyph art next to the class as `GildEffect.png`. Without it, the placeholder icon is used. After
   adding art, run `python tools/bake_glyph_items.py` to build the inventory icon (`GildEffect_Item.png`).
3. **Glyph item.** Nothing to do. Every glyph that is not a starter gets a glyph item automatically, with the recipe
   from `Essence`.
4. **Handbook.** Add a page for it in `Assets/HandBook/HandBook.json` (and its translation in `HandBook.en-US.json`).
   Without a page the glyph still works but is missing from the "?" tab.
5. **Audit.** Run `python tools/glyph_matrix.py`. The list of flags it prints should stay empty.

An effect outside any family derives from `EffectGlyph` directly, sets `Targets` and overrides the `On*` methods it
needs. Damage always goes through `cast.Strike` and `cast.MagicDamage`, never through `npc.SimpleStrikeNPC`, so
crit, knockback, book power and Vampirism keep working.

## Adding a form
A form overrides `Produces`, `UseTime` and `Cast`. `Glyphs/Tier1/Forms/TouchForm.cs` is a good small example: it finds
what is under the cursor and calls one of `cast.HitNPC`, `HitTile`, `HitPoint` or `HitPlayer`.

A flying form uses the shared bolt in `Glyphs/Common/SpellBolt.cs`. `SpellBolt.Fire<T>` spawns the bolts with Split,
Radius, Pierce and Bounce already applied, and a subclass changes the flight through a handful of hooks:

| Hook | Use |
|---|---|
| `Steer` | Change the velocity each tick (a wisp following the cursor). |
| `BasePierce` | Pierce the bolt has without the augment. |
| `RehitCooldown` | Allow hitting the same creature again after a while. |
| `OnLastHit` | React when Pierce runs out (Boomerang turns back). |
| `OnTileCollide` | What happens on a wall. The helpers `TryBounce` and `ImpactTile` do the usual bounce and hit. |
| `OnStrike` | Extra work after each creature hit. |
| `Touches` | A hit area larger than the hitbox. |

Homing, Accelerate, Phase, Ricochet and Shatter are handled by `SpellBolt` itself, so a new flying form gets
them for free.

A projectile that is set up after it spawns (colour, size, a curve) must send that setup to other players. See
"Projectiles" on the [multiplayer page](multiplayer.md).

## Adding an augment
An augment needs a new value in `AugmentStat`, a matching field in `GlyphStats`, and code in every glyph that should
react to it. Because of that, an augment touches more files than any other glyph. Prefer an effect when the idea can be
expressed as one.

## Renaming or removing a glyph
- **Rename:** keep the old class name in `LegacyNames`. Learned glyphs, saved spells and glyph items are mapped to the
  new class on load.
- **Remove:** delete the class. Saved spells that used it load with that slot empty, and its glyph item disappears.
  If it shipped in a release, add its name to `Spell.Removed`: it is then dropped from saved spells and scrolls, so an old
  scroll still casts the rest of its chain.

## New glyph checklist
1. **Tier, kind, mana.** Compare with glyphs of the same tier. Forms cost 0 to 2 mana, effects 1 to 3, augments 0 to 2;
   utilities such as teleports cost more.
2. **Family.** Find the family the effect belongs to and inherit its base class. Write code only for the exceptions.
   If no family fits, be ready to say why.
3. **Exceptions.** Which target or augment means something special here? Anything that acts on the rest of the chain is
   a flow effect. Set `Harmful` if it can hurt players and `Shared` if allies around the caster should get it.
4. **Price.** Damage goes through `cast.MagicDamage`, which applies book power, Amplify and the costs of Split and
   Radius. A heavy glyph sets `CastWeight`; a glyph that must not appear twice sets `OncePerSpell`.
5. **Source.** For a crafted glyph, pick an essence that sounds like the effect and is available at that stage of the
   game. For a found glyph, set `Loot`.
6. **Bosses and multiplayer.** Effects that move creatures are halved or skipped on bosses. Anything that changes a
   creature's state needs a sync (see the [multiplayer page](multiplayer.md)).
7. **Abuse.** Look for ways to stack it, spam it or combine it for free speed, damage or resources.
8. **Test.** Try it on its own form, with Split and Radius, after a Delay, and against a boss.
