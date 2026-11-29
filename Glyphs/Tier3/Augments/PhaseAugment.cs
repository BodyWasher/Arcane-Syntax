using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Augments
{
	/// <summary>Flying form passes through blocks without hitting them (useless with Dig, by design).</summary>
	public class PhaseAugment : AugmentGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 2;
		public override AugmentStat Stat => AugmentStat.Phase;
		public override int PlaceholderIcon => ItemID.CrystalVileShard;
		public override Color InkColor => new(190, 150, 255);

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.SoulofNight, 5);
			recipe.AddIngredient(ItemID.SoulofLight, 5);
			recipe.AddIngredient(ItemID.SoulofSight, 10);
		}
	}
}
