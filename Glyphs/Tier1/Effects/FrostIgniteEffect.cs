using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Status;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects
{
	/// <summary>Frost Ignite: the Frostburn debuff; strong with Amplify. Craft: 10 ice torches.</summary>
	public class FrostIgniteEffect : AfflictionEffect
	{
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.IceTorch;
		public override Color InkColor => new(120, 200, 255);
		public override InkStyle InkStyle => InkStyle.Frost;

		// the cold flame rises as sparks like fire; Chill crumbles as flakes
		protected override Core.Status.AfflictionLook.Motion PixelMotion => Core.Status.AfflictionLook.Motion.Rise;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.IceTorch, 10);

		protected override int Buff => BuffID.Frostburn;
		protected override int StrongBuff => BuffID.Frostburn2;
		protected override int BaseSeconds => 4;
		protected override int SecondsPerExtend => 3;
	}
}
