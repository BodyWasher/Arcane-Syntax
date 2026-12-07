using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Hunter: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class HunterEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Hunter;
		protected override int Potion => ItemID.HunterPotion;
		public override Color InkColor => new(255, 150, 80);
		public override InkStyle InkStyle => InkStyle.Arcane;
	}
}
