using System.Collections.Generic;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneSyntax.Glyphs.Common
{
	/// <summary>
	/// Terrain effects over an area a form swept (the Ring's disk, the Slash blade's arc), like an effect Radius: digging gives every
	/// solid block of the area one area-digging hit (<see cref="SpellCast.DigChance"/>), other terrain effects (biome conversion)
	/// run on every third block of a grid, their own square covers the gaps.
	/// </summary>
	public static class TerrainSweep
	{
		/// <summary>Dig strength of a sweeping form, like one Radius.</summary>
		public const float Chance = 0.75f;

		const int GridStep = 3;

		/// <summary>Runs the spell's terrain effects on <paramref name="tiles"/> (each given once by the caller). Owner only.</summary>
		public static void Run(SpellCast cast, IEnumerable<Point> tiles) {
			if (cast == null || cast.Caster.whoAmI != Main.myPlayer)
				return;
			var form = cast.Spell.Form;
			foreach (var e in cast.Spell.Effects) {
				if (!e.Glyph.ShapesTerrain || form.Ignores(e.Glyph))
					continue;
				foreach (var t in tiles) {
					if (!WorldGen.InWorld(t.X, t.Y, 2))
						continue;
					if (e.Glyph.Digs) {
						if (WorldGen.SolidOrSlopedTile(t.X, t.Y)) {
							if (e.Glyph is PickaxeEffect pick)
								pick.SweepHit(cast, t, e.Stats);
							else
								e.Glyph.OnTile(cast, t, e.Stats);
						}
					}
					else if (t.X % GridStep == 0 && t.Y % GridStep == 0)
						e.Glyph.OnTile(cast, t, e.Stats);
				}
			}
		}

		/// <summary>The tiles whose centres lie between the radii <paramref name="from"/> and <paramref name="to"/> around <paramref name="center"/>.</summary>
		public static List<Point> Band(Vector2 center, float from, float to) {
			var list = new List<Point>();
			if (to <= from)
				return list;
			int r = (int)(to / 16f) + 1;
			var c = center.ToTileCoordinates();
			for (int x = c.X - r; x <= c.X + r; x++)
				for (int y = c.Y - r; y <= c.Y + r; y++) {
					float d = Vector2.Distance(new Vector2(x, y).ToWorldCoordinates(), center);
					if (d >= from && d < to)
						list.Add(new Point(x, y));
				}
			return list;
		}

		/// <summary>The tiles under the line from <paramref name="a"/> to <paramref name="b"/>, <paramref name="width"/> px wide, not yet in <paramref name="seen"/> (added to it).</summary>
		public static List<Point> Line(Vector2 a, Vector2 b, float width, HashSet<Point> seen) {
			var list = new List<Point>();
			Utils.PlotTileLine(a, b, System.Math.Max(width, 1f), (x, y) => {
				var p = new Point(x, y);
				if (seen.Add(p))
					list.Add(p);
				return true;
			});
			return list;
		}
	}
}
