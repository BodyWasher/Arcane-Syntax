using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects.Potions
{
	/// <summary>Summoning: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class SummoningEffect : PotionBuffEffect
	{
		protected override int Buff => BuffID.Summoning;
		protected override int Potion => ItemID.SummoningPotion;
		public override Color InkColor => new(170, 120, 255);
		public override InkStyle InkStyle => InkStyle.Arcane;
	}
}
