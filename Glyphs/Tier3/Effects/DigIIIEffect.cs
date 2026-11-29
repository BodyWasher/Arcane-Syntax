using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using ArcaneSyntax.Glyphs.Common;
using Terraria.Localization;

namespace ArcaneSyntax.Glyphs.Tier3.Effects
{
	/// <summary>Pickaxe power 150 (adamantite, titanium).</summary>
	public class DigIIIEffect : PickaxeEffect
	{
		public override int Tier => 3;
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.MythrilPickaxe;
		public override Color InkColor => new(90, 220, 170);
		public override InkStyle InkStyle => InkStyle.Earth;

		public const int PickPower = 150;
		public const string EssenceGroup = "ArcaneSyntax:MythrilBar";

		public override void AddRecipeGroups() =>
			RecipeGroup.RegisterGroup(EssenceGroup, new RecipeGroup(
				() => Language.GetTextValue("Mods.ArcaneSyntax.RecipeGroups.MythrilBar"), ItemID.MythrilBar, ItemID.OrichalcumBar));

		public override void Essence(Recipe recipe) => recipe.AddRecipeGroup(EssenceGroup, 10);

		protected override int Pick => PickPower;
	}
}
