using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Love: vanilla potion buff, a joke (see <see cref="PotionBuffEffect"/>).</summary>
	public class LoveEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Lovestruck;
		protected override int Potion => ItemID.LovePotion;
		public override Color InkColor => new(255, 120, 170);
		public override InkStyle InkStyle => InkStyle.Blood;
	}
}
