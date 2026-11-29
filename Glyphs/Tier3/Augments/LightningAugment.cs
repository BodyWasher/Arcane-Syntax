using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Augments
{
	/// <summary>Chain lightning: after a hit the arc jumps to 2 nearby creatures (10 tiles) and the whole chain fires on them at 60%; on an effect only that effect jumps. Each extra stack adds 2 jumps.</summary>
	public class LightningAugment : AugmentGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 2;
		public override AugmentStat Stat => AugmentStat.Chain;
		public override int PlaceholderIcon => ItemID.NimbusRod;
		public override Color InkColor => new(120, 170, 255);
		public override int CastWeight => 2;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.RainCloud, 10);
			recipe.AddIngredient(ItemID.SoulofFlight, 3);
		}
	}
}
