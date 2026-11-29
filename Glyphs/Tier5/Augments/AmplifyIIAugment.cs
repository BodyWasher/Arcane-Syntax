using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Augments
{
	/// <summary>Amplify II: +100% power to the glyph on its left in one slot; counts as one Amplify toward the per-spell limit and takes two of the three per-glyph places.</summary>
	public class AmplifyIIAugment : AugmentGlyph
	{
		public override int Tier => 5;
		public override int ManaCost => 2;
		public override AugmentStat Stat => AugmentStat.PowerII;
		public override int PlaceholderIcon => ItemID.FragmentStardust;
		public override Color InkColor => new(150, 220, 110);

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.FallenStar, 10);
			recipe.AddIngredient(ItemID.FragmentStardust, 5);
		}
	}
}
