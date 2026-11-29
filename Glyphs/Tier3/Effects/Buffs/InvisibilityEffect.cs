using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects.Buffs
{
	/// <summary>Vanilla potion buff on self: enemies notice you less (see <see cref="PotionBuffEffect"/>).</summary>
	public class InvisibilityEffect : PotionBuffEffect
	{
		protected override int Buff => BuffID.Invisibility;
		protected override int Potion => ItemID.InvisibilityPotion;
		public override Color InkColor => new(200, 200, 230);
		public override InkStyle InkStyle => InkStyle.Shadow;
	}
}
