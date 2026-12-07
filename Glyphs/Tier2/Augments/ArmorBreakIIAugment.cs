using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Augments
{
	/// <summary>Armor Break II: the glyph to its left ignores 12 defense; with other sources the biggest counts in full, each next at half (<see cref="GlyphStats.CombineArmor"/>).</summary>
	public class ArmorBreakIIAugment : AugmentGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 2;
		public override int CastWeight => 2;
		public override AugmentStat Stat => AugmentStat.ArmorBreakII;
		public override int PlaceholderIcon => ItemID.SharkToothNecklace;
		public override Color InkColor => new(120, 180, 90);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.SharkToothNecklace);
	}
}
