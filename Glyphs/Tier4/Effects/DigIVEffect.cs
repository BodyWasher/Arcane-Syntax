using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using ArcaneSyntax.Glyphs.Common;

namespace ArcaneSyntax.Glyphs.Tier4.Effects
{
	/// <summary>Pickaxe power 210 (chlorophyte, Lihzahrd bricks).</summary>
	public class DigIVEffect : PickaxeEffect
	{
		public override int Tier => 4;
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.Picksaw;
		public override Color InkColor => new(120, 220, 90);
		public override InkStyle InkStyle => InkStyle.Nature;

		public const int PickPower = 210;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.ChlorophyteBar, 10);

		protected override int Pick => PickPower;
	}
}
