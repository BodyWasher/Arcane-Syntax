using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>Gills: vanilla potion buff, breathe underwater (see <see cref="PotionBuffEffect"/>).</summary>
	public class GillsEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Gills;
		protected override int Potion => ItemID.GillsPotion;
		public override Color InkColor => new(90, 170, 220);
		public override InkStyle InkStyle => InkStyle.Water;
	}
}
