using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Fishing: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class FishingEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Fishing;
		protected override int Potion => ItemID.FishingPotion;
		public override Color InkColor => new(90, 190, 230);
		public override InkStyle InkStyle => InkStyle.Water;
	}
}
