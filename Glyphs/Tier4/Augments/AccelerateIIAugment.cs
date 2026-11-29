using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Augments
{
	/// <summary>Two Accelerates (+100% speed) in one slot.</summary>
	public class AccelerateIIAugment : AugmentGlyph
	{
		public override int Tier => 4;
		public override int ManaCost => 2;
		public override AugmentStat Stat => AugmentStat.SpeedII;
		public override int PlaceholderIcon => ItemID.SoulofFlight;
		public override Color InkColor => new(210, 245, 255);

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.SoulofFlight, 10);
			recipe.AddIngredient(ItemID.Ectoplasm, 3);
		}
	}
}
