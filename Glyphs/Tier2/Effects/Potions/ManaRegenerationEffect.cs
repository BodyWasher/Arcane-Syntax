using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects.Potions
{
	/// <summary>Mana Regeneration: vanilla potion buff (see <see cref="PotionBuffEffect"/>).</summary>
	public class ManaRegenerationEffect : PotionBuffEffect
	{
		protected override int Buff => BuffID.ManaRegeneration;
		protected override int Potion => ItemID.ManaRegenerationPotion;
		public override Color InkColor => new(120, 140, 255);
		public override InkStyle InkStyle => InkStyle.Arcane;
	}
}
