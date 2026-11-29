using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Augments
{
	/// <summary>Pierce: the bolt of the form before it passes through 2 more targets per Pierce. Craft: 25 jester's arrows.</summary>
	public class PierceAugment : AugmentGlyph
	{
		public override int ManaCost => 1;
		public override AugmentStat Stat => AugmentStat.Pierce;
		public override int PlaceholderIcon => ItemID.JestersArrow;
		public override Color InkColor => new(255, 240, 170);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.JestersArrow, 25);
	}
}
