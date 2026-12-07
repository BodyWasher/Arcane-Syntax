using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects.Biome
{
	/// <summary>Purification: returns blocks to their pure state (see <see cref="ConversionEffect"/>).</summary>
	public class PurificationEffect : ConversionEffect
	{
		public override int Tier => 3;
		protected override int Conversion => BiomeConversionID.Purity;
		protected override int Solution => ItemID.GreenSolution;
		public override Color InkColor => new(120, 220, 110);
		public override InkStyle InkStyle => InkStyle.Nature;
	}
}
