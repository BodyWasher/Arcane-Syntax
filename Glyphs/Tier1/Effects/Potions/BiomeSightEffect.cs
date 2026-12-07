using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Biome Sight: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class BiomeSightEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.BiomeSight;
		protected override int Potion => ItemID.BiomeSightPotion;
		public override Color InkColor => new(200, 120, 255);
		public override InkStyle InkStyle => InkStyle.Arcane;
	}
}
