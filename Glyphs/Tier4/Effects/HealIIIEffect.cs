using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Effects
{
	/// <summary>+15 HP. One Heal of any tier per spell, weighs 5 glyphs.</summary>
	public class HealIIIEffect : HealingEffect
	{
		public override int Tier => 4;
		public override int ManaCost => 5;
		public override int PlaceholderIcon => ItemID.LifeFruit;
		public override Color InkColor => new(255, 90, 130);
		public override InkStyle InkStyle => InkStyle.Holy;
		public override int CastWeight => 5;

		public const int HealAmount = 15;

		protected override int Amount => HealAmount;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.LifeFruit, 3);

	}
}
