using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Builder: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class BuilderEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Builder;
		protected override int Potion => ItemID.BuilderPotion;
		public override Color InkColor => new(210, 170, 110);
		public override InkStyle InkStyle => InkStyle.Earth;
	}
}
