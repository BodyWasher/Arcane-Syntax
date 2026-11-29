using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>
	/// Dig II: like Dig I with power 100 (Molten Pickaxe): dungeon, hellstone, cobalt. Craft: 10 hellstone bars.
	/// </summary>
	public class DigIIEffect : PickaxeEffect
	{
		public override int Tier => 2;
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.MoltenPickaxe;
		public override Color InkColor => new(230, 110, 50);
		public override InkStyle InkStyle => InkStyle.Fire;

		public const int PickPower = 100;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.HellstoneBar, 10);

		protected override int Pick => PickPower;
	}
}
