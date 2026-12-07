using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>Ironskin: vanilla potion buff, +8 defense (see <see cref="PotionBuffEffect"/>).</summary>
	public class IronskinEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Ironskin;
		protected override int Potion => ItemID.IronskinPotion;
		public override Color InkColor => new(190, 190, 160);
		public override InkStyle InkStyle => InkStyle.Earth;
	}
}
