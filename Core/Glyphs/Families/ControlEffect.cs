using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneSyntax.Core.Glyphs.Families
{
	/// <summary>
	/// Family "Control" (docs/guide/spells.md): moves or holds a target (Push, Launch, Plummet, Chill, Snare, Honey, Featherfall).
	/// A glyph describes what it does to one creature (<see cref="ControlCreature"/>) and to a player; harmful ones need PvP on others.
	/// </summary>
	public abstract class ControlEffect : EffectGlyph
	{
		public override SpellTarget Targets => SpellTarget.Creature | SpellTarget.Self;

		public const float SpreadTiles = 3f;
		public const float SpreadTilesPerRadius = 2f;

		/// <summary>What the effect does to one creature.</summary>
		protected abstract void ControlCreature(SpellCast cast, NPC npc, GlyphStats stats);

		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) {
			ControlCreature(cast, npc, stats);
			if (stats.Radius <= 0)
				return;
			float range = 16f * (SpreadTiles + SpreadTilesPerRadius * (stats.Radius - 1));
			foreach (var other in Main.ActiveNPCs) {
				if (other == npc || !SpellCast.CanTarget(other) || SpellCast.Reach(other, npc.Center) > range)
					continue;
				if (cast.FirstSplash(this, other))
					ControlCreature(cast, other, stats);
			}
			for (int i = 0; i < 14; i++) {
				Core.Visuals.InkSparks.Spawn(npc.Center + Main.rand.NextVector2CircularEdge(range, range), Vector2.Zero, InkColor * 0.61f, 0.9f, Core.Visuals.InkSparks.Motion.Float, glow: true);
			}
		}

		/// <summary>Slow pace from Accelerate: x2 per level (strength x1.5 per level, see the glyph).</summary>
		public static int Tempo(GlyphStats stats) => 1 << System.Math.Clamp(stats.Speed, 0, 3);
	}
}
