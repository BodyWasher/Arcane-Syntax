using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Augments
{
	/// <summary>Radius: a wider area for the glyph before it (Dig, Explosion). Craft: 10 grenades.</summary>
	public class RadiusAugment : AugmentGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 1;
		public override AugmentStat Stat => AugmentStat.Radius;
		public override int PlaceholderIcon => ItemID.Grenade;
		public override Color InkColor => new(255, 200, 120);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Grenade, 10);
	}
}
