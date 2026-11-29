using ArcaneSyntax.Spellbooks.Tier3;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Spellbooks.Tier4
{
	/// <summary>
	/// Archmage Spellbook (tier 4, after Plantera): 9 chain slots, 9 spells, power x7. Spectral cover. Recipe: Mage
	/// Spellbook + 10 spectre bars + ectoplasm, Crystal Ball.
	/// </summary>
	public class ArchmageSpellbook : SpellbookItem
	{
		public override int Tier => 4;
		public override int Slots => 9;
		public override int Pages => 9;
		public override float Power => 7f;

		protected override void SetBookDefaults() {
			Item.width = 30;
			Item.height = 26;
			Item.rare = ItemRarityID.Yellow;
			Item.value = Item.sellPrice(gold: 10);
		}

		public override void AddRecipes() {
			CreateRecipe()
				.AddIngredient<MageSpellbook>()
				.AddIngredient(ItemID.SpectreBar, 10)
				.AddIngredient(ItemID.Ectoplasm)
				.AddTile(TileID.CrystalBall)
				.Register();
		}
	}
}
