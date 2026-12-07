using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Augments
{
	/// <summary>Economy: the glyph to its left costs half its mana and deals 25% less; once per glyph.</summary>
	public class EconomyAugment : AugmentGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 0;
		public override AugmentStat Stat => AugmentStat.Economy;
		public override int PlaceholderIcon => ItemID.NaturesGift;
		public override Color InkColor => new(120, 180, 90);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.NaturesGift);
	}
}
