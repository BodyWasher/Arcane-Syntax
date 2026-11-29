using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneSyntax.Glyphs.Common
{
	/// <summary>
	/// Where to put what an effect creates (Water, Lava, Ice). A solid hit block cannot hold it, so the free neighbour cell on the caster's side is used
	/// (a wall gives its side, a floor the cell above, a ceiling the cell below).
	/// </summary>
	public static class Placement
	{
		/// <summary>
		/// Center of a square of radius <paramref name="radius"/> at block <paramref name="tile"/>: the free side, pushed out by the radius so the square stays out of the wall.
		/// </summary>
		public static Point CenterBeside(SpellCast cast, Point tile, int radius) {
			if (!WorldGen.SolidTile(tile.X, tile.Y))
				return tile;
			var step = FreeStep(cast, tile);
			return new Point(tile.X + step.X * (1 + radius), tile.Y + step.Y * (1 + radius));
		}

		/// <summary>Step to a free neighbour cell: along the main axis toward the caster, then the second axis, then up.</summary>
		static Point FreeStep(SpellCast cast, Point tile) {
			var toCaster = cast.Caster.Center - tile.ToWorldCoordinates();
			var alongX = new Point(toCaster.X >= 0 ? 1 : -1, 0);
			var alongY = new Point(0, toCaster.Y >= 0 ? 1 : -1);
			var first = System.Math.Abs(toCaster.X) >= System.Math.Abs(toCaster.Y) ? alongX : alongY;
			var second = first == alongX ? alongY : alongX;
			foreach (var s in new[] { first, second, new Point(0, -1) })
				if (WorldGen.InWorld(tile.X + s.X, tile.Y + s.Y, 2) && !WorldGen.SolidTile(tile.X + s.X, tile.Y + s.Y))
					return s;
			return new Point(0, -1);
		}
	}
}
