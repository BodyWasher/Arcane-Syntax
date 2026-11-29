using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects
{
	/// <summary>
	/// Dig I: breaks a block at once, up to platinum pickaxe power (59): meteorite and obsidian yes; hellstone, dungeon bricks and anything needing 65+ no.
	/// Radius (tier 2) digs a square around the block.
	/// </summary>
	public class DigEffect : PickaxeEffect
	{
		public override int ManaCost => 1;
		public override GlyphSource Source => GlyphSource.Starter;
		public override int PlaceholderIcon => ItemID.PlatinumPickaxe;
		public override Color InkColor => new(170, 120, 70);
		public override InkStyle InkStyle => InkStyle.Earth;

		/// <summary>Platinum pickaxe power.</summary>
		public const int PickPower = 59;

		protected override int Pick => PickPower;
	}
}
