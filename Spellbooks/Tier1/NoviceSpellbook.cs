using Terraria.ID;

namespace ArcaneSyntax.Spellbooks.Tier1
{
	/// <summary>Novice Spellbook (tier 1): given at the start, 3 chain slots, 3 spells.</summary>
	public class NoviceSpellbook : SpellbookItem
	{
		// Texture: NoviceSpellbook.png next to the class (32x32).

		public override int Tier => 1;
		public override int Slots => 3;
		public override int Pages => 3;
		public override float Power => 1f;

		protected override void SetBookDefaults() {
			Item.width = 30;
			Item.height = 26;
			Item.rare = ItemRarityID.Blue;
			Item.value = Terraria.Item.sellPrice(silver: 20);   // not zero, or the Goblin Tinkerer will not reforge it
		}

		/// <summary>
		/// For characters created before the mod (or who lost the book): cheap and available from the start, 10 any
		/// wood and 2 fallen stars at a work bench. The vanilla Book will not do: it is dungeon-only.
		/// </summary>
		public override void AddRecipes() {
			CreateRecipe()
				.AddRecipeGroup(Terraria.ID.RecipeGroupID.Wood, 10)
				.AddIngredient(ItemID.FallenStar, 2)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}
}
