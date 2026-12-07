using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Augments
{
	/// <summary>Armor Break IV: the glyph to its left ignores 30 defense; with other sources the biggest counts in full, each next at half (<see cref="GlyphStats.CombineArmor"/>).</summary>
	public class ArmorBreakIVAugment : AugmentGlyph
	{
		public override int Tier => 4;
		public override int ManaCost => 4;
		public override int CastWeight => 2;
		public override AugmentStat Stat => AugmentStat.ArmorBreakIV;
		public override int PlaceholderIcon => ItemID.ChlorophyteBar;
		public override Color InkColor => new(120, 180, 90);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.ChlorophyteBar, 10).AddIngredient(ItemID.Ectoplasm);
	}
}
