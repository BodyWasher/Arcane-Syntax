using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>
	/// Heal I: +5 HP; levels scale with tier (II 10, III 15), not with book power or Amplify. One Heal of any level per spell, and for cast speed it weighs like 3 glyphs (II 4, III 5);
	/// the book's free weight does not forgive it. Acts on players: self, or players in the area of area forms. Craft: healing potion.
	/// </summary>
	public class HealEffect : HealingEffect
	{
		public override int Tier => 2;
		public override int ManaCost => 3;
		public override int PlaceholderIcon => ItemID.HealingPotion;   // icon is the potion itself, like potion glyphs
		public override bool IsPotion => true;   // a vanilla potion icon: listed with the potions
		public override Color InkColor => new(255, 120, 150);
		public override InkStyle InkStyle => InkStyle.Holy;
		public override int CastWeight => 3;

		public const int HealAmount = 5;

		protected override int Amount => HealAmount;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.HealingPotion);

	}
}
