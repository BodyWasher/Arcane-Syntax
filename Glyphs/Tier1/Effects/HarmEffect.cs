using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier1.Effects
{
	/// <summary>Harm: magic damage to a creature, 10 x book power, +50% per Amplify; ignores 5 defense.</summary>
	public class HarmEffect : StrikeEffect
	{
		public override bool Rapid => true;
		public override int ManaCost => 2;
		public override GlyphSource Source => GlyphSource.Starter;
		public override int PlaceholderIcon => ItemID.Ruby;
		public override Color InkColor => new(220, 70, 70);

		public const int BaseDamage = 10;

		protected override float Base => BaseDamage;
		protected override int IgnoresDefense => 5;
	}
}
