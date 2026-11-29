using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Augments
{
	/// <summary>Split: the form before it fires 2 more bolts in a fan. Craft: 3 lenses.</summary>
	public class SplitAugment : AugmentGlyph
	{
		public override int ManaCost => 2;
		public override AugmentStat Stat => AugmentStat.Split;
		public override int PlaceholderIcon => ItemID.Lens;
		public override Color InkColor => new(200, 230, 255);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Lens, 3);
	}
}
