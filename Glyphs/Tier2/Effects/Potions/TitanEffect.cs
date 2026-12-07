using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects.Potions
{
	/// <summary>Titan: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class TitanEffect : PotionBuffEffect
	{
		protected override int Buff => BuffID.Titan;
		protected override int Potion => ItemID.TitanPotion;
		public override Color InkColor => new(170, 160, 190);
		public override InkStyle InkStyle => InkStyle.Earth;
	}
}
