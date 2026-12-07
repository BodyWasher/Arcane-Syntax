using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Status;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects
{
	/// <summary>
	/// Contagion: every debuff on the creature jumps to up to 4 creatures within 6 tiles (+3 per Radius), with the time it has
	/// left. Damage over time on them grows with the caster's book like a fresh affliction. Hang debuffs first, then spread.
	/// </summary>
	public class ContagionEffect : EffectGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 3;
		public override bool Harmful => true;
		public override SpellTarget Targets => SpellTarget.Creature;
		public override AugmentStat AcceptedAugments => AugmentStat.Radius;
		public override int PlaceholderIcon => ItemID.RottenChunk;
		public override Color InkColor => new(150, 200, 70);
		public override InkStyle InkStyle => InkStyle.Nature;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.SoulofNight, 5).AddIngredient(ItemID.VialofVenom, 3);

		public const float BaseTiles = 6f;
		public const float TilesPerRadius = 3f;
		public const int MaxTargets = 4;

		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) {
			float range = 16f * (BaseTiles + TilesPerRadius * stats.Radius);
			int spread = 0;
			foreach (var other in Main.ActiveNPCs) {
				if (spread >= MaxTargets + 2 * stats.Radius)
					break;
				if (other == npc || !SpellCast.CanTarget(other) || SpellCast.Reach(other, npc.Center) > range || !cast.FirstSplash(this, other))
					continue;
				bool any = false;
				for (int b = 0; b < NPC.maxBuffs; b++) {
					int type = npc.buffType[b];
					if (type <= 0 || npc.buffTime[b] <= 0 || !Main.debuff[type])
						continue;
					AfflictionNPC.Apply(other, type, npc.buffTime[b], cast.Book.Power);
					any = true;
				}
				if (!any)
					continue;
				spread++;
				var from = npc.Center;
				for (int i = 0; i < 10; i++)
					InkSparks.Spawn(Vector2.Lerp(from, other.Center, i / 10f), Main.rand.NextVector2Circular(0.8f, 0.8f), InkColor, 0.8f, InkSparks.Motion.Float, glow: true);
			}
			if (spread > 0)
				SoundEngine.PlaySound(SoundID.NPCDeath13 with { Volume = 0.4f, Pitch = 0.4f }, npc.Center);
			else
				cast.Fizzle(this, npc.Center);
		}
	}
}
