using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Augments
{
	/// <summary>Area of two Radius for the damage cut of one (-25%); accepts whatever Radius accepts.</summary>
	public class RadiusIIAugment : AugmentGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 1;
		public override AugmentStat Stat => AugmentStat.RadiusII;
		public override int PlaceholderIcon => ItemID.Dynamite;
		public override Color InkColor => new(255, 170, 90);

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.Grenade, 10);
			recipe.AddIngredient(ItemID.SoulofMight, 3);
		}
	}
}
