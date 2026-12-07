using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects.Potions
{
	/// <summary>Inferno: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class InfernoEffect : PotionBuffEffect
	{
		protected override int Buff => BuffID.Inferno;
		protected override int Potion => ItemID.InfernoPotion;
		public override Color InkColor => new(255, 110, 40);
		public override InkStyle InkStyle => InkStyle.Fire;
	}
}
