using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Augments
{
	/// <summary>Precision: +15% crit chance on the glyph to its left (a form: the whole chain); weight 0.</summary>
	public class PrecisionAugment : AugmentGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 1;
		public override int CastWeight => 0;   // weighs nothing: +10% crit was not worth a slot and a weight (user)
		public override AugmentStat Stat => AugmentStat.Precision;
		public override int PlaceholderIcon => ItemID.BlackLens;
		public override Color InkColor => new(120, 180, 90);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.BlackLens);
	}
}
