using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects
{
	/// <summary>12 x book power damage that ignores 20 defense, with heavy knockback; the answer to armored hardmode mobs.</summary>
	public class CrushEffect : StrikeEffect
	{
		public override bool Rapid => true;
		public override int Tier => 3;
		public override int ManaCost => 5;
		public override int PlaceholderIcon => ItemID.PaladinsHammer;
		public override Color InkColor => new(200, 160, 110);
		public override InkStyle InkStyle => InkStyle.Earth;
		public override int CastWeight => 2;

		public const int BaseDamage = 12;
		public const int ArmorPenetration = 20;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.SoulofMight, 10);

		protected override float Base => BaseDamage;
		protected override float Knockback => 9f;
		protected override int IgnoresDefense => ArmorPenetration;
	}
}
