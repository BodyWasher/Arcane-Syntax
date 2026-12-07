using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Warmth: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class WarmthEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Warmth;
		protected override int Potion => ItemID.WarmthPotion;
		public override Color InkColor => new(255, 140, 90);
		public override InkStyle InkStyle => InkStyle.Fire;
	}
}
