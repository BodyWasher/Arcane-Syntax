using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Stink: vanilla potion buff, a joke (see <see cref="PotionBuffEffect"/>).</summary>
	public class StinkEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Stinky;
		protected override int Potion => ItemID.StinkPotion;
		public override Color InkColor => new(150, 200, 80);
		public override InkStyle InkStyle => InkStyle.Nature;
	}
}
