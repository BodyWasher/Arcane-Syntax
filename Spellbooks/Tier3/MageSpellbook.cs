using ArcaneSyntax.Spellbooks.Tier2;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Spellbooks.Tier3
{
	/// <summary>
	/// Mage Spellbook (tier 3, hardmode): 7 chain slots, 7 spells, power x4. Recipe: Apprentice Spellbook + Spell Tome
	/// + 10 souls of light, Crystal Ball.
	/// </summary>
	public class MageSpellbook : SpellbookItem
	{
		public override int Tier => 3;
		public override int Slots => 7;
		public override int Pages => 7;
		public override float Power => 4f;

		protected override void SetBookDefaults() {
			Item.width = 30;
			Item.height = 26;
			Item.rare = ItemRarityID.LightRed;
			Item.value = Item.sellPrice(gold: 5);
		}

		public override void AddRecipes() {
			CreateRecipe()
				.AddIngredient<ApprenticeSpellbook>()
				.AddIngredient(ItemID.SpellTome)
				.AddIngredient(ItemID.SoulofLight, 10)
				.AddTile(TileID.CrystalBall)
				.Register();
		}
	}
}
