using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects.Biome
{
	/// <summary>Hallow: turns blocks into the Hallow (see <see cref="ConversionEffect"/>).</summary>
	public class HallowEffect : ConversionEffect
	{
		public override int Tier => 3;
		protected override int Conversion => BiomeConversionID.Hallow;
		protected override int Solution => ItemID.BlueSolution;
		public override Color InkColor => new(120, 200, 255);
		public override InkStyle InkStyle => InkStyle.Holy;
	}
}
