using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects.Potions
{
	/// <summary>Heartreach: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class HeartreachEffect : PotionBuffEffect
	{
		protected override int Buff => BuffID.Heartreach;
		protected override int Potion => ItemID.HeartreachPotion;
		public override Color InkColor => new(255, 110, 140);
		public override InkStyle InkStyle => InkStyle.Blood;
	}
}
