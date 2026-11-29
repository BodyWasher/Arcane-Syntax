using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Augments
{
	/// <summary>A flying bolt bursts into 3 shards on impact, each carrying the whole chain at 50%.</summary>
	public class ShatterAugment : AugmentGlyph
	{
		public override int Tier => 4;
		public override int ManaCost => 2;
		public override AugmentStat Stat => AugmentStat.Shatter;
		public override int PlaceholderIcon => ItemID.CrystalBullet;
		public override Color InkColor => new(255, 170, 230);

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.CrystalBullet, 50);
		}
	}
}
