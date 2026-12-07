using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Calm: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class CalmEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Calm;
		protected override int Potion => ItemID.CalmingPotion;
		public override Color InkColor => new(170, 220, 255);
		public override InkStyle InkStyle => InkStyle.Wind;
	}
}
