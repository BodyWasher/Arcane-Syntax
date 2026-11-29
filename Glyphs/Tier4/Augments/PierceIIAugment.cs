using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Augments
{
	/// <summary>Two Pierces (+4 targets) in one slot.</summary>
	public class PierceIIAugment : AugmentGlyph
	{
		public override int Tier => 4;
		public override int ManaCost => 2;
		public override AugmentStat Stat => AugmentStat.PierceII;
		public override int PlaceholderIcon => ItemID.JestersArrow;
		public override Color InkColor => new(230, 230, 170);

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.JestersArrow, 50);
			recipe.AddIngredient(ItemID.Ectoplasm, 3);
		}
	}
}
