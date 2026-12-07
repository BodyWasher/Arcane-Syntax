# Spells

This page follows a spell from the moment the player builds it in the editor to the moment it damages a creature.
The handbook in game explains the same rules from the player's side.

## Three kinds of glyphs
A chain always starts with one **form**, followed by **effects** and **augments**.

- A **form** decides how the spell travels and what it lands on. A Projectile flies to the cursor, Touch acts at the
  cursor, Self acts on the caster. When the form lands, it reports a target: a creature, a tile, a point in the air or
  a player.
- An **effect** does something to that target: damage, a debuff, digging, light, a teleport.
- An **augment** changes the glyph directly to its left. Amplify after Harm makes Harm stronger. Split after
  Projectile makes the projectile fire several bolts.

Some effects control the rest of the chain instead of acting on the target. These are **flow effects**: Delay holds
everything to its right for a moment, Echo runs it now and again later. They exist because augments only ever look
left, so anything that needs to affect what follows has to be an effect of its own.

## From data to a cast

**`Spell`** (`Core/Spells/Spell.cs`) is plain data: a name and a list of glyph class names. It is what the character
saves. It does no checking and resolves names to glyphs only on request.

**`SpellRules`** (`Core/Spells/SpellRules.cs`) is the only place that validates a chain: book tier, learned glyphs,
length, the limits on repeats and on Amplify, glyphs allowed once per spell. It also computes mana and tells which
glyphs do nothing in their position. The editor and the cast both use it. `BookLimits` in the same file describes a
book: its tier, slots, pages, power, mana discount and free weight.

**`CompiledSpell`** (`Core/Spells/CompiledSpell.cs`) is a checked chain ready to cast. It groups the augments with the
glyph they belong to, so the form gets its `FormStats` and every effect becomes an `EffectEntry` with its own
`GlyphStats`. It also works out the spell's mana, weight, cast time, colour and material. Augments that do nothing in
their place are dropped here, which is why an effect never has to guard against an augment it does not understand.

**`GlyphStats`** (`Core/Glyphs/GlyphKind.cs`) is a small struct of counters: how many Amplify, Split, Radius, Pierce
and so on sit after a glyph. It also holds the derived numbers, such as the damage multiplier from Amplify or the price
paid for Split and Radius.

## Casting

1. The player clicks with a book. `SpellbookItem.Shoot` builds a `SpellCast`: the caster, the compiled spell, the
   book's limits and the aim point.
2. The form's `Cast(cast)` runs. A simple form looks for a target right away. Touch, for example, checks what lies
   under the cursor and calls `cast.HitNPC`, `HitTile`, `HitPoint` or `HitPlayer`. A flying form spawns bolts instead,
   and each bolt calls the same methods when it hits something.
3. A hit walks through the effects in order (`SpellCast.Run`). Each effect is handed to `SpellHit.Apply`, which picks
   the right method on the effect: `OnNPC`, `OnTile`, `OnPoint` or `OnPlayer`.
4. If the effect cannot act on this kind of target, the cast fizzles at that spot with a few sparks and a click. Nothing
   in a chain is forbidden; a pointless combination simply does nothing.
5. When the creature dies partway through the chain, effects that deal damage at a point (Explosion) still fire at the
   spot where it stood. The rest of the chain stops.

`SpellCast` carries everything the effects need to share during one cast: the damage scale set by the form, armour
penetration, which creatures an explosion has already touched, a budget for things that must not multiply endlessly.
A bolt keeps its own copy of the cast (`SpellCast.Fork`), so changes made for one bolt never leak into the others.

## Damage
Every damaging effect calls `cast.MagicDamage(base, stats)`. The result is

```
base damage × book power × Amplify × effect Radius and Split price × repeat ladder × form price
```

and then the player's magic damage bonuses on top. Mana never grows with the book; damage does. Actual damage to a
creature goes through `SpellCast.Strike`, which applies knockback, crit and armour penetration and is the single place
where Vampirism can heal from. Damage to players goes through `SpellCast.HurtPlayer`, which knows about PvP and about
"around me" spells that must spare the caster.

All effects that deal direct damage share one repeat ladder: the second of them in a chain deals 50%, the third 25%,
whatever their kind. Without that rule, stacking different damage effects would be the obvious best spell.

## Weight and cast speed
Every glyph has a weight, usually 1. A chain up to weight 2 casts at the form's own speed; each point above that slows
the cast by 15%. Higher books forgive part of the weight, except the weight of healing, which no book forgives. A Delay
that actually delays something makes the cast faster, because the spell already waits. The formulas are in
`CompiledSpell.UseTimeFor`, and the per-book numbers in `BookLimits`.

## Flow effects, Lightning and other branches
- **Delay** stores the target (`SpellHit.Freeze`) and asks `SpellScheduler` to run the rest of the chain later. When
  the time comes, `SpellHit.Refresh` checks whether the creature is still there and falls back to the point where it
  was.
- **Echo** lets the chain continue now and schedules a weaker copy for later.
- **Lightning** on a form runs the whole chain again on nearby creatures; on an effect, only that effect jumps. A jump
  runs in a branch, a forked cast with lower damage that never jumps again.
- **Split, Shatter, Echo and Lightning** rely on the same tool underneath: a forked cast with its own damage scale.
  A weaker copy also cuts its dig strength (`SpellCast.DigChance`), so it digs like an area hit, not at once.

## Effect families
Many effects behave the same way and differ only in numbers. Their shared behaviour lives in family base classes in
`Core/Glyphs/Families`:

| Family | Examples | What the base class handles |
|---|---|---|
| `StrikeEffect` | Harm, Crush, Explosion | Damage on every kind of target, the Radius splash, the shared repeat ladder. |
| `AfflictionEffect` | Ignite, Poison, Bleed | Debuffs on creatures and players, damage over time scaled by the book, Extend. |
| `ControlEffect` | Push, Launch, Snare | Moving or holding a target; bosses and immovable creatures are skipped. |
| `HealingEffect` | Heal I to III | Healing once per cast, fatigue against repeated heals. |
| `MarkEffect` | Vampirism, Greed | A mark on a creature that pays off later. |

Families that need digging or block placement (`TerrainEffect`, `PickaxeEffect`, `LiquidEffect`, `PotionBuffEffect`)
live in `Glyphs/Common`, because `Core` must not depend on that code. A glyph in a family usually sets a few numbers
and overrides one method for its exception. Ignite, for instance, is a plain affliction except that on a wet creature
it bursts into steam.

## States on creatures and players
Effects that last (slows, damage over time, marks, a creature being thrown) store their state in a `GlobalNPC` or
`ModPlayer` in `Core/Status` or next to the glyph. Each state class has one static entry point (`Apply`, `Start`,
`Mark`) that effects call. That entry point is also where multiplayer sync happens, see the
[multiplayer page](multiplayer.md).

Some states react to each other. A wet creature turns Ignite into steam and doubles Lightning, a bleeding one makes
Poison work faster. These reactions are in `Core/Status/Reactions.cs` and are called from the family that reacts.

## Scrolls
A scroll is a spell written into a stackable item. It stores the chain together with the power, crit and limits of the
book that wrote it (`BookLimits.ForScroll`), and it casts through the same path as a book. Anyone can use it, without
knowing the glyphs. Forms that are normally held down (Flamethrower, Stream, Needles) fire a short burst from a single scroll
(`FormGlyph.ScrollBurst`).
