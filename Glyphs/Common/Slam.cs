using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Common
{
	/// <summary>
	/// Throw down to a surface (Plummet, Levitation): the creature is moved by us, not by gravity, so flyers and wall-passers also hit the nearest surface (block or platform) below.
	/// A platform it stands on (point blank) is skipped, so the throw punches through it; solid floor is never skipped.
	/// </summary>
	public static class Slam
	{
		/// <summary>Worm head or segment: not thrown, like all control.</summary>
		public static bool IsWorm(NPC npc) => npc.realLife >= 0 || npc.aiStyle == NPCAIStyleID.Worm;

		/// <summary>Whether it can be thrown: not a boss or worm, and it takes knockback.</summary>
		public static bool Movable(NPC npc) => !npc.boss && !IsWorm(npc) && npc.knockBackResist > 0f;

		/// <summary>How many px under the feet still count as point blank (standing or hanging right above a platform).</summary>
		const float PointBlank = 24f;

		/// <summary>Row of the point-blank platform under the feet (within <see cref="PointBlank"/>) or -1.</summary>
		public static int PlatformUnder(NPC npc) {
			float bottom = npc.position.Y + npc.height;
			int left = (int)(npc.position.X / 16f), right = (int)((npc.position.X + npc.width - 1) / 16f);
			for (int row = (int)((bottom - 2f) / 16f); row * 16f <= bottom + PointBlank; row++) {
				if (row * 16f < bottom - 2f || row < 0 || row >= Main.maxTilesY)
					continue;
				for (int x = System.Math.Max(0, left); x <= System.Math.Min(Main.maxTilesX - 1, right); x++) {
					var tile = Main.tile[x, row];
					if (!tile.HasUnactuatedTile)
						continue;
					if (Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType])
						return -1;   // solid floor comes first: nothing to skip
					if (Main.tileSolidTop[tile.TileType])
						return row;
				}
			}
			return -1;
		}

		/// <summary>
		/// One throw step of <paramref name="speed"/> px down: the creature is put on the first surface below and true is returned.
		/// <paramref name="skipRow"/> is the point-blank platform row, whose platforms do not count.
		/// </summary>
		public static bool Step(NPC npc, float speed, int skipRow = -1) {
			npc.velocity = Vector2.Zero;
			float bottom = npc.position.Y + npc.height;
			float to = bottom + speed;
			int left = (int)(npc.position.X / 16f), right = (int)((npc.position.X + npc.width - 1) / 16f);
			for (int row = (int)(bottom / 16f); row <= (int)(to / 16f); row++) {
				if (row * 16f < bottom - 0.5f || row < 0 || row >= Main.maxTilesY)
					continue;   // this row is already inside us: not a floor
				for (int x = System.Math.Max(0, left); x <= System.Math.Min(Main.maxTilesX - 1, right); x++) {
					var tile = Main.tile[x, row];
					if (!tile.HasUnactuatedTile)
						continue;
					bool solid = Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType];
					bool platform = Main.tileSolidTop[tile.TileType];
					if (solid || platform && row != skipRow) {
						npc.position.Y = row * 16f - npc.height;
						return true;
					}
				}
			}
			npc.position.Y += speed;
			return false;
		}
	}
}
