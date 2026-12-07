using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>Mining: vanilla potion buff, faster digging (see <see cref="PotionBuffEffect"/>).</summary>
	public class MiningEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Mining;
		protected override int Potion => ItemID.MiningPotion;
		public override Color InkColor => new(200, 170, 110);
		public override InkStyle InkStyle => InkStyle.Earth;
	}
}
