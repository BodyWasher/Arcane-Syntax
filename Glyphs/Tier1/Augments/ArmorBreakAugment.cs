using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Augments
{
	/// <summary>Armor Break I: the glyph to its left ignores 5 defense; with other sources the biggest counts in full, each next at half (<see cref="GlyphStats.CombineArmor"/>).</summary>
	public class ArmorBreakAugment : AugmentGlyph
	{
		public override int ManaCost => 2;
		public override int CastWeight => 2;
		public override AugmentStat Stat => AugmentStat.ArmorBreak;
		public override int PlaceholderIcon => ItemID.SharkFin;
		public override Color InkColor => new(120, 180, 90);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.SharkFin, 3).AddRecipeGroup(RecipeGroupID.IronBar, 5);
	}
}
