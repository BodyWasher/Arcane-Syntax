using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects.Buffs
{
	/// <summary>Vanilla potion buff on self: +20% health (see <see cref="PotionBuffEffect"/>).</summary>
	public class LifeforceEffect : PotionBuffEffect
	{
		public override int Tier => 3;
		protected override int Buff => BuffID.Lifeforce;
		protected override int Potion => ItemID.LifeforcePotion;
		public override Color InkColor => new(255, 120, 160);
		public override InkStyle InkStyle => InkStyle.Holy;
	}
}
