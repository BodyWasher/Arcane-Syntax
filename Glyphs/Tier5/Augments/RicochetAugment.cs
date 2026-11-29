using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Augments
{
	/// <summary>Ricochet: after a creature hit the bolt turns toward the nearest unhit enemy within 30 tiles, twice per Ricochet, without spending Pierce.</summary>
	public class RicochetAugment : AugmentGlyph
	{
		public override int Tier => 5;
		public override int ManaCost => 2;
		public override AugmentStat Stat => AugmentStat.Ricochet;
		public override int PlaceholderIcon => ItemID.ChlorophyteBullet;
		public override Color InkColor => new(150, 230, 170);

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.ChlorophyteBullet, 50);
			recipe.AddIngredient(ItemID.LunarBar, 3);
		}
	}
}
