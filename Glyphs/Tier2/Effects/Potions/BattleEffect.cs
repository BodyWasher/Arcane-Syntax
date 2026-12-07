using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects.Potions
{
	/// <summary>Battle: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class BattleEffect : PotionBuffEffect
	{
		protected override int Buff => BuffID.Battle;
		protected override int Potion => ItemID.BattlePotion;
		public override Color InkColor => new(220, 80, 120);
		public override InkStyle InkStyle => InkStyle.Blood;
	}
}
