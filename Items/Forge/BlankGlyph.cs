using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Items.Forge
{
	/// <summary>
	/// Blank glyph of a tier: the workpiece that the Scribe's Desk fills with essence (the glyph item's recipe). A tier
	/// N glyph needs a blank of tier N. Art: the grey empty frame from the book over the tier background.
	/// </summary>
	public abstract class BlankGlyph : ModItem
	{
		public abstract int Tier { get; }

		/// <summary>Blank glyphs by tier (item type).</summary>
		static readonly Dictionary<int, int> byTier = new();

		/// <summary>Item type of the blank glyph of the tier, or 0 if there is none.</summary>
		public static int TypeFor(int tier) => byTier.TryGetValue(tier, out int t) ? t : 0;

		/// <summary>Own texture next to the class: tier background + grey frame (BlankGlyphI/II/III.png).</summary>
		public override string Texture => "ArcaneSyntax/Items/Forge/" + Name;

		public override void SetStaticDefaults() {
			byTier[Tier] = Type;
			Item.ResearchUnlockCount = 25;
		}

		public override void Unload() => byTier.Clear();

		public override void SetDefaults() {
			Item.width = 22;
			Item.height = 22;
			Item.maxStack = 9999;
			Item.rare = Tier >= 5 ? ItemRarityID.Red : Tier >= 4 ? ItemRarityID.Yellow : Tier >= 3 ? ItemRarityID.LightRed : Tier >= 2 ? ItemRarityID.Green : ItemRarityID.White;
			Item.value = Item.sellPrice(silver: 5 * Tier);
		}
	}

	/// <summary>Blank Glyph I: 10 any wood + 1 fallen star, Scribe's Desk.</summary>
	public class BlankGlyphI : BlankGlyph
	{
		public override int Tier => 1;

		public override void AddRecipes() {
			CreateRecipe()
				.AddRecipeGroup(RecipeGroupID.Wood, 10)
				.AddIngredient(ItemID.FallenStar)
				.AddTile<GlyphForgeTile>()
				.Register();
		}
	}

	/// <summary>Blank Glyph II: 10 iron/lead ore + 3 demonite/crimtane ore, Scribe's Desk.</summary>
	public class BlankGlyphII : BlankGlyph
	{
		public override int Tier => 2;

		public override void AddRecipes() {
			CreateRecipe()
				.AddRecipeGroup(ForgeRecipeGroups.IronOre, 10)
				.AddRecipeGroup(ForgeRecipeGroups.EvilOre, 3)
				.AddTile<GlyphForgeTile>()
				.Register();
		}
	}

	/// <summary>Blank Glyph III: 5 cobalt/palladium bars + 2 souls of light + 2 souls of night, Scribe's Desk.</summary>
	public class BlankGlyphIII : BlankGlyph
	{
		public override int Tier => 3;

		public override void AddRecipes() {
			CreateRecipe()
				.AddRecipeGroup(ForgeRecipeGroups.CobaltBar, 5)
				.AddIngredient(ItemID.SoulofLight, 2)
				.AddIngredient(ItemID.SoulofNight, 2)
				.AddTile<GlyphForgeTile>()
				.Register();
		}
	}

	/// <summary>Blank Glyph IV: 5 chlorophyte bars + 1 ectoplasm, Scribe's Desk.</summary>
	public class BlankGlyphIV : BlankGlyph
	{
		public override int Tier => 4;

		public override void AddRecipes() {
			CreateRecipe()
				.AddIngredient(ItemID.ChlorophyteBar, 5)
				.AddIngredient(ItemID.Ectoplasm)
				.AddTile<GlyphForgeTile>()
				.Register();
		}
	}

	/// <summary>Blank Glyph V: 3 luminite ore + 1 any lunar fragment, Scribe's Desk. Pearl tier background.</summary>
	public class BlankGlyphV : BlankGlyph
	{
		public override int Tier => 5;

		public override void AddRecipes() {
			CreateRecipe()
				.AddIngredient(ItemID.LunarOre, 3)
				.AddRecipeGroup(ForgeRecipeGroups.LunarFragment)
				.AddTile<GlyphForgeTile>()
				.Register();
		}
	}
}
