using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Augments
{
	/// <summary>Fuse: form augments to its right apply after a delay in flight (<c>SpellBolt.LateStageTicks</c>), so Projectile, Fuse, Split splits the bolt in mid-air.
	/// Flying forms only; once per spell.</summary>
	public class FuseAugment : AugmentGlyph
	{
		public override int Tier => 5;
		public override int ManaCost => 2;
		public override AugmentStat Stat => AugmentStat.Fuse;
		public override string OncePerSpell => "Fuse";
		public override int PlaceholderIcon => ItemID.Detonator;
		public override Color InkColor => new(255, 190, 120);

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.Detonator);
			recipe.AddIngredient(ItemID.LunarBar, 3);
		}
	}
}
