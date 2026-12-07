using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Effects
{
	/// <summary>Mushroom: turns blocks into a glowing mushroom biome (see <see cref="ConversionEffect"/>).</summary>
	public class MushroomEffect : ConversionEffect
	{
		public override int Tier => 4;
		protected override int Conversion => BiomeConversionID.GlowingMushroom;
		protected override int Solution => ItemID.DarkBlueSolution;
		public override Color InkColor => new(90, 120, 255);
		public override InkStyle InkStyle => InkStyle.Nature;

		/// <summary>
		/// The vanilla dark blue solution only turns jungle grass into mushroom grass, so on ordinary ground it did nothing.
		/// The glyph makes its own ground first: dirt becomes mud, any surface grass becomes mushroom grass.
		/// </summary>
		protected override void Prepare(Point at, int size) {
			for (int x = at.X - size; x <= at.X + size; x++)
				for (int y = at.Y - size; y <= at.Y + size; y++) {
					if (!WorldGen.InWorld(x, y, 10))
						continue;
					var tile = Main.tile[x, y];
					if (!tile.HasTile)
						continue;
					ushort type = tile.TileType;
					if (type == TileID.Dirt)
						tile.TileType = TileID.Mud;
					else if (type is TileID.Grass or TileID.CorruptGrass or TileID.CrimsonGrass or TileID.HallowedGrass or TileID.JungleGrass
						or TileID.GolfGrass or TileID.GolfGrassHallowed)
						tile.TileType = TileID.MushroomGrass;
					else
						continue;
					WorldGen.SquareTileFrame(x, y);
				}
		}
	}
}
