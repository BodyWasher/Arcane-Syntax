using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>Endurance (tier 2: the potion exists before hardmode): vanilla potion buff on self, -10% damage taken (see <see cref="PotionBuffEffect"/>).</summary>
	public class EnduranceEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Endurance;
		protected override int Potion => ItemID.EndurancePotion;
		public override Color InkColor => new(170, 170, 190);
		public override InkStyle InkStyle => InkStyle.Earth;
	}
}
