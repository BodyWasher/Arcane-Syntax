using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects
{
	/// <summary>+10 HP. One Heal of any tier per spell, weighs 4 glyphs; does not scale with book power or Amplify.</summary>
	public class HealIIEffect : HealingEffect
	{
		public override int Tier => 3;
		public override int ManaCost => 4;
		public override int PlaceholderIcon => ItemID.GreaterHealingPotion;
		public override bool IsPotion => true;   // a vanilla potion icon: listed with the potions
		public override Color InkColor => new(255, 100, 140);
		public override InkStyle InkStyle => InkStyle.Holy;
		public override int CastWeight => 4;

		public const int HealAmount = 10;

		protected override int Amount => HealAmount;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.GreaterHealingPotion);

	}
}
