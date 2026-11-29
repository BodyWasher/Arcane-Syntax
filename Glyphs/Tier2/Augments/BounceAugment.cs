using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Augments
{
	/// <summary>Bounce: the flying form before it bounces off walls 3 times. Find: locked gold dungeon chests.</summary>
	public class BounceAugment : AugmentGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 1;
		public override AugmentStat Stat => AugmentStat.Bounce;
		public override int PlaceholderIcon => ItemID.WaterBolt;
		public override Color InkColor => new(80, 170, 255);
		public override GlyphSource Source => GlyphSource.Found;
		public override GlyphLoot Loot => new() { ChestStyle = 2, ChestChance = 0.25f };
	}
}
