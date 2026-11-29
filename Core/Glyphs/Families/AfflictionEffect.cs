using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Status;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneSyntax.Core.Glyphs.Families
{
	/// <summary>
	/// Family "Affliction" (docs/guide/spells.md): damage over time and slows. A glyph supplies the vanilla debuff and its seconds.
	/// Creatures get the debuff (damage scales with book power); players get the vanilla debuff, on others only with PvP.
	/// </summary>
	public abstract class AfflictionEffect : EffectGlyph
	{
		public override bool Harmful => true;
		public override bool Rapid => true;   // a debuff only refreshes
		public override SpellTarget Targets => SpellTarget.Creature | SpellTarget.Self | SpellTarget.Ally;
		public override AugmentStat AcceptedAugments => AugmentStat.Power | AugmentStat.Duration | AugmentStat.Radius | AugmentStat.Speed;

		/// <summary>Radius: the debuff spreads to creatures around the target (3 tiles, +2 per further Radius).</summary>
		public const float SpreadTiles = 3f;
		public const float SpreadTilesPerRadius = 2f;

		/// <summary>Vanilla debuff (BuffID).</summary>
		protected abstract int Buff { get; }

		/// <summary>Debuff used with Amplify (Ignite becomes Hellfire); if different, the first Amplify goes into it.</summary>
		protected virtual int StrongBuff => Buff;

		/// <summary>Debuff applied to a player when it differs (Bleed uses vanilla Bleeding).</summary>
		protected virtual int PlayerBuff => Buff;

		protected abstract int BaseSeconds { get; }
		protected abstract int SecondsPerExtend { get; }

		/// <summary>Pace from Accelerate: x2 per level.</summary>
		public static int Tempo(GlyphStats stats) => 1 << System.Math.Clamp(stats.Speed, 0, 3);

		/// <summary>Duration in ticks: seconds with Extend, divided by the pace (at least half a second).</summary>
		protected int Ticks(GlyphStats stats) =>
			System.Math.Max(30, 60 * (BaseSeconds + SecondsPerExtend * stats.Duration) / Tempo(stats));

		protected int BuffFor(GlyphStats stats) => stats.Power > 0 ? StrongBuff : Buff;

		/// <summary>Damage-over-time strength: book power x Amplify (+50% each, except those spent on the strong debuff).</summary>
		protected float PowerFor(SpellCast cast, GlyphStats stats) {
			int amplify = stats.Power - (StrongBuff != Buff && stats.Power > 0 ? 1 : 0);
			return cast.Book.Power * (1f + GlyphStats.PowerPerAmplify * amplify);
		}

		/// <summary>Applies the debuff to one creature.</summary>
		protected virtual void AfflictCreature(SpellCast cast, NPC npc, GlyphStats stats) =>
			AfflictionNPC.Apply(npc, BuffFor(stats), Ticks(stats), PowerFor(cast, stats), Tempo(stats));

		/// <summary>Debuff and its look: the creature sheds pixels of the glyph's material while it lasts (<see cref="Status.AfflictionLook"/>).</summary>
		void Afflict(SpellCast cast, NPC npc, GlyphStats stats) {
			AfflictCreature(cast, npc, stats);
			Status.AfflictionLook.Mark(npc, PixelStyle, InkColor, Ticks(stats), PixelMotion, PixelDensity);
		}

		/// <summary>Pixel material of the debuff on a creature (the glyph's material by default).</summary>
		protected virtual Visuals.InkStyle PixelStyle => InkStyle;

		/// <summary>How the pixels leave the body (by material by default).</summary>
		protected virtual Status.AfflictionLook.Motion PixelMotion => Status.AfflictionLook.MotionFor(PixelStyle);

		/// <summary>Pixel density multiplier.</summary>
		protected virtual float PixelDensity => 1f;

		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) {
			Afflict(cast, npc, stats);
			if (stats.Radius <= 0)
				return;
			float range = 16f * (SpreadTiles + SpreadTilesPerRadius * (stats.Radius - 1));
			foreach (var other in Main.ActiveNPCs) {
				if (other == npc || !SpellCast.CanTarget(other) || SpellCast.Reach(other, npc.Center) > range)
					continue;
				if (cast.FirstSplash(this, other))
					Afflict(cast, other, stats);
			}
			for (int i = 0; i < 14; i++) {
				Core.Visuals.InkSparks.Spawn(npc.Center + Main.rand.NextVector2CircularEdge(range, range), Vector2.Zero, InkColor * 0.61f, 0.9f, Core.Visuals.InkSparks.Motion.Float, glow: true);
			}
		}

		/// <summary>On a player: the vanilla debuff (pace and book power do not apply to vanilla debuffs).</summary>
		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			int buff = stats.Power > 0 && StrongBuff != Buff ? StrongBuff : PlayerBuff;
			GiveDebuff(target, buff, Ticks(stats) * Tempo(stats));
		}

		/// <summary>Debuffs a player: the caster directly, others through the vanilla net message.</summary>
		protected static void GiveDebuff(Player target, int buff, int ticks) {
			if (target.whoAmI == Main.myPlayer)
				target.AddBuff(buff, ticks, quiet: false);
			else if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.AddPlayerBuff, -1, -1, null, target.whoAmI, buff, ticks);
		}
	}
}
