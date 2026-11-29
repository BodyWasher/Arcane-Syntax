using ArcaneSyntax.Glyphs.Common;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Forms.Spores
{
	/// <summary>
	/// Spores (find: mushroom biome, dropped by mushroom creatures): a ring of 6 spores around the player that slowly spreads; each triggers on the first creature or block.
	/// </summary>
	public class SporesForm : FormGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 2;
		public override GlyphSource Source => GlyphSource.Found;
		public override GlyphLoot Loot => new() {
			Npcs = new int[] { NPCID.ZombieMushroom, NPCID.ZombieMushroomHat, NPCID.AnomuraFungus, NPCID.FungiBulb, NPCID.MushiLadybug },
			NpcDropDenominator = 20,
		};
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 30;
		public override int PlaceholderIcon => ItemID.GlowingMushroom;
		public override Color InkColor => new(90, 140, 255);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments | AugmentStat.Duration;   // Extend lengthens its life

		public const int Count = 6;
		public const float Speed = 2.4f;


		/// <summary>A ring of 6 spores; Split doubles them (each at 70%).</summary>
		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var stats = SpellBolt.Prepare(cast);
			int count = Count * GlyphStats.SplitParts(stats.Split);
			float offset = Main.rand.NextFloat(MathHelper.TwoPi);
			for (int i = 0; i < count; i++) {
				var dir = Vector2.UnitX.RotatedBy(offset + MathHelper.TwoPi * i / count);
				SpellBolt.Spawn<SporeBolt>(cast, player.Center + dir * 20f, dir * Speed, stats);
			}
		}
	}
}
