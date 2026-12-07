using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Crate: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class CrateEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Crate;
		protected override int Potion => ItemID.CratePotion;
		public override Color InkColor => new(200, 150, 90);
		public override InkStyle InkStyle => InkStyle.Earth;
	}
}
