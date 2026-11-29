using ArcaneSyntax.Glyphs.Tier2.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Effects
{
	/// <summary>Like Delay, but half a second.</summary>
	public class DelayIIEffect : DelayEffect
	{
		public override int Tier => 4;
		public override int PlaceholderIcon => ItemID.Timer1Second;
		public override Color InkColor => new(220, 220, 180);
		public override string[] LegacyNames => new[] { "DelayIIAugment" };
		public override int Ticks => 30;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.Timer1Second);
			recipe.AddIngredient(ItemID.Ectoplasm, 3);
		}
	}
}
