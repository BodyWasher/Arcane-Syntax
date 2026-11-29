using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects.Buffs
{
	/// <summary>Vanilla potion buff on self: attackers take damage (see <see cref="PotionBuffEffect"/>).</summary>
	public class ThornsEffect : PotionBuffEffect
	{
		protected override int Buff => BuffID.Thorns;
		protected override int Potion => ItemID.ThornsPotion;
		public override Color InkColor => new(110, 170, 70);
		public override InkStyle InkStyle => InkStyle.Nature;
	}
}
