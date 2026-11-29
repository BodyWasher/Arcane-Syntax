using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects.Buffs
{
	/// <summary>Vanilla potion buff on self: +10% damage (see <see cref="PotionBuffEffect"/>).</summary>
	public class WrathEffect : PotionBuffEffect
	{
		protected override int Buff => BuffID.Wrath;
		protected override int Potion => ItemID.WrathPotion;
		public override Color InkColor => new(200, 40, 40);
		public override InkStyle InkStyle => InkStyle.Fire;
	}
}
