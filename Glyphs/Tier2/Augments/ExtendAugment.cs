using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Augments
{
	/// <summary>Extend: longer buffs and debuffs of the glyph before it. Craft: copper or tin watch.</summary>
	public class ExtendAugment : AugmentGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 1;   // a repeat costs double: 1, 2, 4
		public override AugmentStat Stat => AugmentStat.Duration;
		public override int PlaceholderIcon => ItemID.CopperWatch;
		public override Color InkColor => new(220, 220, 180);

		public const string WatchGroup = "ArcaneSyntax:CopperOrTinWatch";

		public override void Essence(Recipe recipe) => recipe.AddRecipeGroup(WatchGroup);

		public override void AddRecipeGroups() =>
			RecipeGroup.RegisterGroup(WatchGroup, new RecipeGroup(
				() => Terraria.Localization.Language.GetTextValue("Mods.ArcaneSyntax.RecipeGroups.CopperWatch"), ItemID.CopperWatch, ItemID.TinWatch));
	}
}
