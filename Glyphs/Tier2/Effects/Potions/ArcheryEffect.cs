using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects.Potions
{
	/// <summary>Archery: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class ArcheryEffect : PotionBuffEffect
	{
		protected override int Buff => BuffID.Archery;
		protected override int Potion => ItemID.ArcheryPotion;
		public override Color InkColor => new(150, 220, 120);
		public override InkStyle InkStyle => InkStyle.Nature;
	}
}
