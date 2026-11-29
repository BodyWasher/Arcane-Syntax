using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Augments
{
	/// <summary>Split II: the parts of two Splits (x4) in one slot, with damage per part cut like one Split (70%); with Homing each part still deals 25%.</summary>
	public class SplitIIAugment : AugmentGlyph
	{
		public override int Tier => 5;
		public override int ManaCost => 3;
		public override AugmentStat Stat => AugmentStat.SplitII;
		public override int PlaceholderIcon => ItemID.Lens;
		public override Color InkColor => new(210, 235, 255);

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.Lens, 10);
			recipe.AddIngredient(ItemID.LunarBar, 3);
		}
	}
}
