using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Effects
{
	/// <summary>Dig V: pickaxe power 225 (luminite).</summary>
	public class DigVEffect : PickaxeEffect
	{
		public override int Tier => 5;
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.SolarFlarePickaxe;
		public override Color InkColor => new(110, 230, 200);
		public override InkStyle InkStyle => InkStyle.Arcane;

		public const int PickPower = 225;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.LunarBar, 10);

		protected override int Pick => PickPower;
	}
}
