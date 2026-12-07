using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Enums;
using Terraria.GameContent.Achievements;

namespace ArcaneSyntax.Glyphs.Common
{
	/// <summary>
	/// Spell bodies cut grass, vines, cobwebs and other cuttable tiles like vanilla attack projectiles. Vanilla cuts only for
	/// friendly projectiles, and ours are not friendly (they deal their damage themselves), so the forms call this. Owner only;
	/// the cut tiles are sent to the server by vanilla.
	/// </summary>
	public static class PlantCutter
	{
		/// <summary>Cuts along the line from <paramref name="a"/> to <paramref name="b"/>, <paramref name="width"/> px wide.</summary>
		public static void Line(Projectile p, Vector2 a, Vector2 b, float width) {
			if (p.owner != Main.myPlayer)
				return;
			Begin(p);
			Utils.PlotTileLine(a, b, System.Math.Max(width, 1f), DelegateMethods.CutTiles);
			AchievementsHelper.CurrentlyMining = false;
		}

		/// <summary>Cuts the tiles whose centres lie between the radii <paramref name="from"/> and <paramref name="to"/> around <paramref name="center"/>.</summary>
		public static void Band(Projectile p, Vector2 center, float from, float to) {
			if (p.owner != Main.myPlayer || to <= from)
				return;
			Begin(p);
			int r = (int)(to / 16f) + 1;
			var c = center.ToTileCoordinates();
			for (int x = c.X - r; x <= c.X + r; x++)
				for (int y = c.Y - r; y <= c.Y + r; y++) {
					if (!WorldGen.InWorld(x, y, 2))
						continue;
					float d = Vector2.Distance(new Vector2(x, y).ToWorldCoordinates(), center);
					if (d >= from && d < to)
						DelegateMethods.CutTiles(x, y);
				}
			AchievementsHelper.CurrentlyMining = false;
		}

		static void Begin(Projectile p) {
			AchievementsHelper.CurrentlyMining = true;
			DelegateMethods.tilecut_0 = TileCuttingContext.AttackProjectile;
			DelegateMethods.tileCutIgnore = Main.player[p.owner].GetTileCutIgnorance(false, p.trap);
		}
	}
}
