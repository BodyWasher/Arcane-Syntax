using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneSyntax.Core.Glyphs.Families
{
	/// <summary>
	/// Family "Strike" (docs/guide/spells.md): instant damage. Targets and augments are described once; a glyph sets only base damage,
	/// knockback and its exceptions. All strikes share one repeat ladder (100/50/25), see <see cref="EffectGlyph.DealsDamage"/>.
	/// </summary>
	public abstract class StrikeEffect : EffectGlyph
	{
		public override bool DealsDamage => true;
		public override int MaxRepeats => GlyphStats.MaxRepeats;
		public override SpellTarget Targets => SpellTarget.Creature | SpellTarget.Self | SpellTarget.Ally;
		public override AugmentStat AcceptedAugments => AugmentStat.Power | AugmentStat.Radius;

		/// <summary>Radius splash: small, so Explosion (3 tiles +2) stays the main area effect.</summary>
		public const float SplashTilesPerRadius = 1.5f;

		/// <summary>Tier 1 base damage (then book power, Amplify and prices apply).</summary>
		protected abstract float Base { get; }

		protected virtual float Knockback => 2f;

		/// <summary>How much of the creature's defense the strike ignores (Crush).</summary>
		protected virtual int IgnoresDefense => 0;

		/// <summary>Base damage against this creature (Retribution grows with debuffs).</summary>
		protected virtual float BaseAgainst(NPC npc) => Base;

		/// <summary>Strike on one creature. "Shatter" reaction: a held target (Snare, Frozen) takes +50% and is released.</summary>
		protected virtual void StrikeCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			float bonus = 1f;
			if (Status.SlowedNPC.IsHeld(npc)) {
				Status.SlowedNPC.Release(npc);
				bonus = Status.Reactions.ShatterBonus;
				Status.Reactions.Show(npc, "Shatter", new Color(200, 235, 255), SoundID.Item27);
			}
			cast.Strike(npc, (int)(cast.MagicDamage(BaseAgainst(npc), stats) * bonus), Knockback, armorPenetration: IgnoresDefense, effectStats: stats);
		}

		/// <summary>
		/// A rapid hit (<see cref="SpellCast.RapidOnly"/>) strikes with this effect as a plain creature hit, without its heavy part.
		/// False for effects whose damage is paid with something other than mana (Blood Price).
		/// </summary>
		public virtual bool PlainOnRapid => true;

		/// <summary>Plain strike: the effect's damage on one creature, no splash, explosions or summons.</summary>
		public void PlainHit(SpellCast cast, NPC npc, GlyphStats stats) =>
			cast.Strike(npc, cast.MagicDamage(BaseAgainst(npc), stats), Knockback, armorPenetration: IgnoresDefense, effectStats: stats);

		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) {
			StrikeCreature(cast, npc, stats);
			Splash(cast, npc, stats);
		}

		/// <summary>Radius splash: the target's neighbours, each once per cast.</summary>
		void Splash(SpellCast cast, NPC center, GlyphStats stats) {
			if (stats.Radius <= 0)
				return;
			float range = 16f * SplashTilesPerRadius * stats.Radius;
			foreach (var npc in Main.ActiveNPCs) {
				if (npc == center || !SpellCast.CanTarget(npc) || SpellCast.Reach(npc, center.Center) > range)
					continue;
				if (cast.FirstSplash(this, npc))
					StrikeCreature(cast, npc, stats);
			}
			for (int i = 0; i < 12; i++) {
				Core.Visuals.InkSparks.Spawn(center.Center + Main.rand.NextVector2CircularEdge(range, range), Vector2.Zero, InkColor * 0.61f, 0.9f, Core.Visuals.InkSparks.Motion.Float, glow: true);
			}
		}

		/// <summary>On a player: the same damage as on a creature (no splash).</summary>
		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) =>
			cast.HurtPlayer(target, cast.MagicDamage(Base, stats), Knockback);
	}
}
