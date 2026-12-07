using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>Water Walking: vanilla potion buff, walk on liquids (see <see cref="PotionBuffEffect"/>).</summary>
	public class WaterWalkingEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.WaterWalking;
		protected override int Potion => ItemID.WaterWalkingPotion;
		public override Color InkColor => new(110, 160, 255);
		public override InkStyle InkStyle => InkStyle.Water;
	}
}
