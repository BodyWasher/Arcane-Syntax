using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Dangersense: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class DangersenseEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Dangersense;
		protected override int Potion => ItemID.TrapsightPotion;
		public override Color InkColor => new(255, 200, 90);
		public override InkStyle InkStyle => InkStyle.Arcane;
	}
}
