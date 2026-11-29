using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>
	/// Illuminate: Spelunker like the other potion glyphs (<see cref="PotionBuffEffect"/>): 60 s on self (+30 s per Extend); with Radius also allies nearby.
	/// Differs: tier 2, mana 2, essence is one potion, and it does not share the one-per-spell potion limit.
	/// </summary>
	public class IlluminateEffect : PotionBuffEffect
	{
		public override int Tier => 2;
		public override int ManaCost => 2;
		public override string OncePerSpell => null;
		protected override int Buff => BuffID.Spelunker;
		protected override int Potion => ItemID.SpelunkerPotion;
		public override Color InkColor => new(255, 215, 90);
		public override InkStyle InkStyle => InkStyle.Holy;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.SpelunkerPotion);
	}
}
