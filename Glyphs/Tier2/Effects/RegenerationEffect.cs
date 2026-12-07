using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>Regeneration: vanilla potion buff, life regeneration (see <see cref="PotionBuffEffect"/>).</summary>
	public class RegenerationEffect : PotionBuffEffect
	{
		public override int Tier => 1;
		protected override int Buff => BuffID.Regeneration;
		protected override int Potion => ItemID.RegenerationPotion;
		public override Color InkColor => new(240, 90, 120);
		public override InkStyle InkStyle => InkStyle.Nature;
	}
}
