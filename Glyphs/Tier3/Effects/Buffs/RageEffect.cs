using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects.Buffs
{
	/// <summary>Vanilla potion buff on self: +12% crit chance (see <see cref="PotionBuffEffect"/>).</summary>
	public class RageEffect : PotionBuffEffect
	{
		protected override int Buff => BuffID.Rage;
		protected override int Potion => ItemID.RagePotion;
		public override Color InkColor => new(230, 70, 70);
		public override InkStyle InkStyle => InkStyle.Fire;
	}
}
