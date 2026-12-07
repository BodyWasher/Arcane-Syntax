using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Flipper: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class FlipperEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Flipper;
		protected override int Potion => ItemID.FlipperPotion;
		public override Color InkColor => new(90, 160, 255);
		public override InkStyle InkStyle => InkStyle.Water;
	}
}
