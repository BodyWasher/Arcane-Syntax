using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Augments
{
	/// <summary>Flying forms fly 50% faster per stack, and so farther.</summary>
	public class AccelerateAugment : AugmentGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 1;
		public override AugmentStat Stat => AugmentStat.Speed;
		public override int PlaceholderIcon => ItemID.SwiftnessPotion;
		public override Color InkColor => new(200, 240, 255);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.SoulofFlight, 5);
	}
}
