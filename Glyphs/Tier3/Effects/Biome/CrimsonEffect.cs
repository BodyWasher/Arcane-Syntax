using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects.Biome
{
	/// <summary>Crimson: turns blocks into the Crimson (see <see cref="ConversionEffect"/>).</summary>
	public class CrimsonEffect : ConversionEffect
	{
		public override int Tier => 3;
		protected override int Conversion => BiomeConversionID.Crimson;
		protected override int Solution => ItemID.RedSolution;
		public override Color InkColor => new(210, 60, 70);
		public override InkStyle InkStyle => InkStyle.Blood;
	}
}
