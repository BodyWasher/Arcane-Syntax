using ArcaneSyntax.Items.Forge;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Items.Scrolls
{
	/// <summary>
	/// Scroll Paper: one sheet per scroll of any tier. 3 silk + 5 gel make 5 sheets at the
	/// Scribe's Desk.
	/// </summary>
	public class ScrollPaper : ModItem
	{
		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 25;

		public override void SetDefaults() {
			Item.width = 28;
			Item.height = 32;
			Item.maxStack = 9999;
			Item.value = Item.sellPrice(copper: 40);
			Item.rare = ItemRarityID.White;
		}

		public override void AddRecipes() {
			CreateRecipe(5)
				.AddIngredient(ItemID.Silk, 3)
				.AddIngredient(ItemID.Gel, 5)
				.AddTile<GlyphForgeTile>()
				.Register();
		}
	}
}
