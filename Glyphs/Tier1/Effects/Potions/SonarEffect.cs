using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Sonar: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class SonarEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Sonar;
		protected override int Potion => ItemID.SonarPotion;
		public override Color InkColor => new(110, 210, 255);
		public override InkStyle InkStyle => InkStyle.Water;
	}
}
