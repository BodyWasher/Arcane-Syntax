using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>Gravity: vanilla gravitation potion buff, flip gravity with up (see <see cref="PotionBuffEffect"/>).</summary>
	public class GravityEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Gravitation;
		protected override int Potion => ItemID.GravitationPotion;
		public override Color InkColor => new(160, 110, 240);
		public override InkStyle InkStyle => InkStyle.Arcane;
	}
}
