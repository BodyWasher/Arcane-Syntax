using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Augments
{
	/// <summary>Flying forms turn toward the nearest target (25 tiles); each stack turns harder and costs 10% damage.</summary>
	public class HomingAugment : AugmentGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 4;
		public override AugmentStat Stat => AugmentStat.Homing;
		public override int PlaceholderIcon => ItemID.ChlorophyteBullet;
		public override Color InkColor => new(120, 230, 140);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.SoulofSight, 5);
	}
}
