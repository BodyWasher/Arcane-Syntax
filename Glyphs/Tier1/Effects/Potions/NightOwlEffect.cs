using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Night Owl: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class NightOwlEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.NightOwl;
		protected override int Potion => ItemID.NightOwlPotion;
		public override Color InkColor => new(150, 170, 255);
		public override InkStyle InkStyle => InkStyle.Shadow;
	}
}
