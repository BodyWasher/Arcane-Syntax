using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects.Buffs
{
	/// <summary>Vanilla potion buff on self: +20% magic damage (see <see cref="PotionBuffEffect"/>).</summary>
	public class MagicPowerEffect : PotionBuffEffect
	{
		protected override int Buff => BuffID.MagicPower;
		protected override int Potion => ItemID.MagicPowerPotion;
		public override Color InkColor => new(90, 120, 255);
	}
}
