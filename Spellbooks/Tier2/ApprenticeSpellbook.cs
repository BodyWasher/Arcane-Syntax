using ArcaneSyntax.Spellbooks.Tier1;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneSyntax.Spellbooks.Tier2
{
	/// <summary>
	/// Apprentice Spellbook (tier 2): 5 chain slots, 5 spells. Recipe: Novice Spellbook + 10 shadow scales / tissue
	/// samples + 5 fallen stars, anvil. Spells live on the character, so the upgrade loses nothing.
	/// </summary>
	public class ApprenticeSpellbook : SpellbookItem
	{
		public override int Tier => 2;
		public override int Slots => 5;
		public override int Pages => 5;
		public override float Power => 2f;

		public const string EvilScale = "ArcaneSyntax:EvilScale";

		protected override void SetBookDefaults() {
			Item.width = 30;
			Item.height = 26;
			Item.rare = ItemRarityID.Green;
			Item.value = Item.sellPrice(gold: 1);
		}

		public override void AddRecipes() {
			CreateRecipe()
				.AddIngredient<NoviceSpellbook>()
				.AddRecipeGroup(EvilScale, 10)
				.AddIngredient(ItemID.FallenStar, 5)
				.AddTile(TileID.Anvils)
				.Register();
		}
	}

	/// <summary>Group "shadow scale or tissue sample" for the Apprentice Spellbook.</summary>
	public class SpellbookRecipeGroups : ModSystem
	{
		public override void AddRecipeGroups() {
			RecipeGroup.RegisterGroup(ApprenticeSpellbook.EvilScale, new RecipeGroup(
				() => Language.GetTextValue("Mods.ArcaneSyntax.RecipeGroups.EvilScale"), ItemID.ShadowScale, ItemID.TissueSample));
		}
	}
}
