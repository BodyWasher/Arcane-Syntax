using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>Swiftness: vanilla potion buff, +25% movement speed (see <see cref="PotionBuffEffect"/>).</summary>
	public class SwiftnessEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Swiftness;
		protected override int Potion => ItemID.SwiftnessPotion;
		public override Color InkColor => new(130, 230, 120);
		public override InkStyle InkStyle => InkStyle.Wind;
	}
}
