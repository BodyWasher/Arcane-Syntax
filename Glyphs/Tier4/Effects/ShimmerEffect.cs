using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Effects
{
	/// <summary>Shimmer: places shimmer like a bucket (see <see cref="LiquidEffect"/>); a third liquid next to Water and Lava.</summary>
	public class ShimmerEffect : LiquidEffect
	{
		public override int Tier => 4;
		public override int ManaCost => 3;
		public override int PlaceholderIcon => ItemID.BottomlessShimmerBucket;
		public override Color InkColor => new(220, 170, 255);
		public override InkStyle InkStyle => InkStyle.Water;
		protected override int Liquid => LiquidID.Shimmer;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.BottomlessShimmerBucket);
	}
}
