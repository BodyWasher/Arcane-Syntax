using ArcaneSyntax.Items.Forge;
using ArcaneSyntax.Spellbooks.Tier4;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Spellbooks.Tier5
{
	/// <summary>
	/// Greatest Wizard Spellbook (tier 5, after the Moon Lord): 11 chain slots, 10 spells (a character has no more
	/// pages), power x11 (the series 1, 2, 4, 7, 11). Pearl cover. Recipe: Archmage Spellbook + 10 luminite bars + 5
	/// any lunar fragments, Ancient Manipulator.
	/// </summary>
	public class GreatestWizardSpellbook : SpellbookItem
	{
		public override int Tier => 5;
		public override int Slots => 11;
		public override int Pages => 10;
		public override float Power => 11f;

		protected override void SetBookDefaults() {
			Item.width = 30;
			Item.height = 32;
			Item.rare = ItemRarityID.Red;
			Item.value = Item.sellPrice(gold: 20);
		}

		public override void AddRecipes() {
			CreateRecipe()
				.AddIngredient<ArchmageSpellbook>()
				.AddIngredient(ItemID.LunarBar, 10)
				.AddRecipeGroup(ForgeRecipeGroups.LunarFragment, 5)
				.AddTile(TileID.LunarCraftingStation)
				.Register();
		}
	}
}
