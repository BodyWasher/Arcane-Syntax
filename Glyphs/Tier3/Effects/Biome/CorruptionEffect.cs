using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects.Biome
{
	/// <summary>Corruption: turns blocks into the Corruption (see <see cref="ConversionEffect"/>).</summary>
	public class CorruptionEffect : ConversionEffect
	{
		public override int Tier => 3;
		protected override int Conversion => BiomeConversionID.Corruption;
		protected override int Solution => ItemID.PurpleSolution;
		public override Color InkColor => new(150, 90, 200);
		public override InkStyle InkStyle => InkStyle.Shadow;
	}
}
