using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Augments
{
	/// <summary>Armor Break V: the glyph to its left ignores 45 defense; with other sources the biggest counts in full, each next at half (<see cref="GlyphStats.CombineArmor"/>).</summary>
	public class ArmorBreakVAugment : AugmentGlyph
	{
		public override int Tier => 5;
		public override int ManaCost => 5;
		public override int CastWeight => 2;
		public override AugmentStat Stat => AugmentStat.ArmorBreakV;
		public override int PlaceholderIcon => ItemID.LunarBar;
		public override Color InkColor => new(120, 180, 90);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.LunarBar, 3);
	}
}
