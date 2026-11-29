using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneSyntax.Items.Forge
{
	/// <summary>
	/// Recipe groups for blank glyphs: iron/lead ore, evil-biome ore, cobalt/palladium bar, any lunar fragment.
	/// </summary>
	public class ForgeRecipeGroups : ModSystem
	{
		public const string IronOre = "ArcaneSyntax:IronOre";
		public const string EvilOre = "ArcaneSyntax:EvilOre";
		public const string CobaltBar = "ArcaneSyntax:CobaltBar";
		public const string LunarFragment = "ArcaneSyntax:LunarFragment";

		public override void AddRecipeGroups() {
			RecipeGroup.RegisterGroup(IronOre, new RecipeGroup(
				() => Language.GetTextValue("Mods.ArcaneSyntax.RecipeGroups.IronOre"), ItemID.IronOre, ItemID.LeadOre));
			RecipeGroup.RegisterGroup(EvilOre, new RecipeGroup(
				() => Language.GetTextValue("Mods.ArcaneSyntax.RecipeGroups.EvilOre"), ItemID.DemoniteOre, ItemID.CrimtaneOre));
			RecipeGroup.RegisterGroup(CobaltBar, new RecipeGroup(
				() => Language.GetTextValue("Mods.ArcaneSyntax.RecipeGroups.CobaltBar"), ItemID.CobaltBar, ItemID.PalladiumBar));
			RecipeGroup.RegisterGroup(LunarFragment, new RecipeGroup(
				() => Language.GetTextValue("Mods.ArcaneSyntax.RecipeGroups.LunarFragment"),
				ItemID.FragmentSolar, ItemID.FragmentVortex, ItemID.FragmentNebula, ItemID.FragmentStardust));
		}
	}
}
