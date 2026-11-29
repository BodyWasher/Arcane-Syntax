using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Items.Forge
{
	/// <summary>
	/// The Scribe's Desk item; places <see cref="GlyphForgeTile"/>. Recipe: 20 stone, 10 any wood, 2 fallen stars at a
	/// work bench.
	/// </summary>
	public class GlyphForge : ModItem
	{
		public override void SetDefaults() {
			Item.DefaultToPlaceableTile(ModContent.TileType<GlyphForgeTile>());
			Item.width = 32;
			Item.height = 34;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 10);
		}

		public override void AddRecipes() {
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 20)
				.AddRecipeGroup(RecipeGroupID.Wood, 10)
				.AddIngredient(ItemID.FallenStar, 2)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}
}
