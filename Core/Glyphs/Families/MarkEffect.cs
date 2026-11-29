using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneSyntax.Core.Glyphs.Families
{
	/// <summary>
	/// Family "Mark" (docs/guide/spells.md): marks a creature that pays off later (Vampirism, Siphon, Greed); place it before the damage.
	/// Creatures only; Radius also marks creatures around; Extend lengthens the mark.
	/// </summary>
	public abstract class MarkEffect : EffectGlyph
	{
		public override SpellTarget Targets => SpellTarget.Creature;
		public override AugmentStat AcceptedAugments => AugmentStat.Power | AugmentStat.Duration | AugmentStat.Radius;

		public const int TicksPerExtend = 120;
		public const float SpreadTiles = 3f;
		public const float SpreadTilesPerRadius = 2f;

		/// <summary>Mark duration without Extend.</summary>
		protected abstract int BaseTicks { get; }

		protected int Ticks(GlyphStats stats) => BaseTicks + TicksPerExtend * stats.Duration;

		/// <summary>Multiplier of the mark's share from Amplify.</summary>
		protected static float ShareScale(GlyphStats stats) => System.MathF.Pow(1.5f, stats.Power);

		/// <summary>Marks one creature.</summary>
		protected abstract void MarkCreature(SpellCast cast, NPC npc, GlyphStats stats);

		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) {
			MarkCreature(cast, npc, stats);
			if (stats.Radius <= 0)
				return;
			float range = 16f * (SpreadTiles + SpreadTilesPerRadius * (stats.Radius - 1));
			foreach (var other in Main.ActiveNPCs) {
				if (other == npc || !SpellCast.CanTarget(other) || SpellCast.Reach(other, npc.Center) > range)
					continue;
				if (cast.FirstSplash(this, other))
					MarkCreature(cast, other, stats);
			}
			for (int i = 0; i < 14; i++) {
				Core.Visuals.InkSparks.Spawn(npc.Center + Main.rand.NextVector2CircularEdge(range, range), Vector2.Zero, InkColor * 0.61f, 0.9f, Core.Visuals.InkSparks.Motion.Float, glow: true);
			}
		}
	}
}
