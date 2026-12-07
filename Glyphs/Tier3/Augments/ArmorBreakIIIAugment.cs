using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Augments
{
	/// <summary>Armor Break III: the glyph to its left ignores 20 defense; with other sources the biggest counts in full, each next at half (<see cref="GlyphStats.CombineArmor"/>).</summary>
	public class ArmorBreakIIIAugment : AugmentGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 3;
		public override int CastWeight => 2;
		public override AugmentStat Stat => AugmentStat.ArmorBreakIII;
		public override int PlaceholderIcon => ItemID.SoulofFright;
		public override Color InkColor => new(120, 180, 90);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.SoulofMight, 5).AddIngredient(ItemID.SoulofFright, 5);
	}
}
