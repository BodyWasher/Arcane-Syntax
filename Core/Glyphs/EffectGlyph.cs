using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneSyntax.Core.Glyphs
{
	/// <summary>Filter tab of an effect in the editor library.</summary>
	public enum EffectCategory
	{
		/// <summary>Direct damage (the shared damage ladder).</summary>
		Damage,
		/// <summary>Harmful without direct damage: afflictions, control, marks.</summary>
		States,
		/// <summary>Good things for the caster and allies: buffs, healing, shields.</summary>
		Buffs,
		/// <summary>Everything else: terrain, liquids, light, travel, flow.</summary>
		World,
	}

	/// <summary>
	/// What the spell does where the form lands. An effect decides what it acts on; override only what you need.
	/// Runs on the casting client only.
	/// </summary>
	public abstract class EffectGlyph : Glyph
	{
		public sealed override GlyphKind Kind => GlyphKind.Effect;

		/// <summary>
		/// Light enough for frequent hits (Orbital Strike pulses every 2 ticks). Other effects are skipped on those hits
		/// and run only on the full hit (every 12 ticks): explosions, summons, control, flow, terrain.
		/// </summary>
		public virtual bool Rapid => false;

		/// <summary>Digs blocks (Dig I-V); reads the form's dig shape (<see cref="Spells.SpellCast.DigShape"/>).</summary>
		public virtual bool Digs => false;

		/// <summary>Changes the terrain itself (digging, biome conversion): runs in terrain-only hits (<see cref="Spells.SpellCast.DigOnly"/>), as on the Ring's circle.</summary>
		public virtual bool ShapesTerrain => Digs;

		/// <summary>
		/// How many times the effect may appear in a spell. Damage effects up to three (repeats hit for 50%, 25%);
		/// debuffs and utilities once, since a repeat only refreshes them.
		/// </summary>
		public virtual int MaxRepeats => 1;

		/// <summary>
		/// Direct damage effect. All of them share one repeat ladder (the 2nd hits for 50%, the 3rd for 25%), and their
		/// weight after the first always slows the cast: the book's free weight does not cover it.
		/// </summary>
		public virtual bool DealsDamage => false;

		/// <summary>
		/// Harmful effect (damages or applies a debuff). On an ally only with PvP; Self + Radius ("around me") skips the caster.
		/// Defaults to damage effects.
		/// </summary>
		public virtual bool Harmful => DealsDamage;

		/// <summary>
		/// Beneficial and shareable (heal, buffs, Light, Honey, Featherfall). With Self + Radius ("around me") only these
		/// reach the caster and nearby allies; everything else affects creatures only.
		/// </summary>
		public virtual bool Shared => false;

		/// <summary>A vanilla potion in glyph form: the book library lists these after the other effects.</summary>
		public virtual bool IsPotion => false;

		/// <summary>Editor filter tab. By default from the flags: damage, harmful, shared or healing, else world.</summary>

		public virtual EffectCategory Category =>
			DealsDamage ? EffectCategory.Damage
			: Harmful ? EffectCategory.States
			: Shared || this is Families.HealingEffect ? EffectCategory.Buffs
			: EffectCategory.World;

		/// <summary>
		/// What the effect acts on. It may follow any form; for a target outside this list it fizzles and the editor greys it.
		/// </summary>
		public abstract SpellTarget Targets { get; }

		/// <summary>
		/// Whether the effect catches a non-solid tile (e.g. a tree trunk) the bolt would otherwise fly through;
		/// if so the flying form stops there and calls <see cref="OnTile"/>.
		/// </summary>
		public virtual bool CatchesTile(Tile tile) => false;

		/// <summary>Hit on a creature.</summary>
		public virtual void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) { }

		/// <summary>Hit on a tile (tile coordinates).</summary>
		public virtual void OnTile(SpellCast cast, Point tile, GlyphStats stats) { }

		/// <summary>Hit on empty space (e.g. Touch into the air).</summary>
		public virtual void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) { }

		/// <summary>Hit on a player (Self form: the caster).</summary>
		public virtual void OnPlayer(SpellCast cast, Player target, GlyphStats stats) { }
	}
}
