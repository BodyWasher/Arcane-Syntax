using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Augments
{
	/// <summary>Amplify: +50% power of the glyph before it (damage, healing, push; Ignite becomes Hellfire). No levels, growth comes from book power.</summary>
	public class AmplifyAugment : AugmentGlyph
	{
		public override int ManaCost => 1;
		public override AugmentStat Stat => AugmentStat.Power;
		public override int PlaceholderIcon => ItemID.FallenStar;
		public override Color InkColor => new(120, 180, 90);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.FallenStar, 3);
	}
}
