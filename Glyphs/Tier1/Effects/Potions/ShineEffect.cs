using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Shine: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class ShineEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Shine;
		protected override int Potion => ItemID.ShinePotion;
		public override Color InkColor => new(255, 240, 150);
		public override InkStyle InkStyle => InkStyle.Holy;
	}
}
