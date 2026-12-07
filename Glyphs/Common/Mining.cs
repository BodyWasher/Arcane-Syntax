using System;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneSyntax.Glyphs.Common
{
	/// <summary>
	/// Shared by the digging effects. A single precise hit breaks a block at once; a spell that hits an area (Radius, Split, a rapid
	/// or sweeping form, see <see cref="SpellCast.DigChance"/>) gives each block one normal pickaxe hit per cast, so hard blocks need several casts and damage accumulates like with a vanilla pickaxe.
	/// </summary>
	public static class Mining
	{
		/// <summary>Whether the cast breaks blocks at once: full dig strength (<see cref="SpellCast.DigChance"/>) and no effect Radius.</summary>
		public static bool Instant(SpellCast cast, int effectRadius) => effectRadius == 0 && cast.DigChance >= 1f;

		/// <summary>
		/// Hit a block with a pickaxe of power <paramref name="pickPower"/> through vanilla PickTile (power rules, sounds, drops, sync). The first hit is a probe:
		/// if the block took no damage it is out of reach and we stop. <paramref name="instant"/> finishes the block this cast. Skips trees and hammer tiles. Returns true if the block broke.
		/// </summary>
		public static bool Hit(Player player, int x, int y, int pickPower, bool instant) {
			if (!WorldGen.InWorld(x, y, 1))
				return false;
			var tile = Main.tile[x, y];
			if (!tile.HasTile || Main.tileAxe[tile.TileType] || Main.tileHammer[tile.TileType])
				return false;
			int type = tile.TileType;
			player.PickTile(x, y, pickPower);
			if (!tile.HasTile || tile.TileType != type)
				return true;
			if (!instant)
				return false;
			int hitIndex = player.hitTile.HitObject(x, y, 1);
			if (player.hitTile.data[hitIndex].damage <= 0)
				return false;   // first hit did no damage: out of reach
			for (int i = 0; i < 12 && tile.HasTile && tile.TileType == type; i++)
				player.PickTile(x, y, pickPower);
			return !tile.HasTile || tile.TileType != type;
		}

		/// <summary>
		/// Dig a square of radius <paramref name="radius"/> around a block; <paramref name="hits"/> is the pickaxe hits per block in area digging.
		/// </summary>
		public static void Dig(SpellCast cast, int cx, int cy, int radius, int pickPower, int hits = 1) {
			bool instant = Instant(cast, radius);
			float chance = instant ? 1f : AreaHitChance(cast, radius);
			for (int x = cx - radius; x <= cx + radius; x++)
				for (int y = cy - radius; y <= cy + radius; y++)
					for (int h = 0; h < (instant ? 1 : hits); h++) {
						if (!instant && Main.rand.NextFloat() >= chance)
							continue;
						if (Hit(cast.Caster, x, y, pickPower, instant))
							break;
					}
		}

		/// <summary>
		/// Dig the shape of a wide form (<see cref="SpellCast.DigShape"/>) plus the effect Radius square around each cell, without repeats. With <paramref name="shapeChance"/> 1 and no effect Radius
		/// every block breaks at once; otherwise area digging: a pickaxe hit with chance <paramref name="shapeChance"/> x 0.75 per effect Radius.
		/// </summary>
		public static void DigShape(SpellCast cast, int cx, int cy, Point[] shape, float shapeChance, int effectRadius, int pickPower, int hits = 1) {
			bool instant = shapeChance >= 1f && effectRadius == 0;
			float chance = MathHelper.Clamp(shapeChance * MathF.Pow(GlyphStats.RadiusDamage, effectRadius), 0.05f, 1f);
			var done = new System.Collections.Generic.HashSet<Point>();
			foreach (var o in shape)
				for (int x = cx + o.X - effectRadius; x <= cx + o.X + effectRadius; x++)
					for (int y = cy + o.Y - effectRadius; y <= cy + o.Y + effectRadius; y++) {
						if (!done.Add(new Point(x, y)))
							continue;
						for (int h = 0; h < (instant ? 1 : hits); h++) {
							if (!instant && Main.rand.NextFloat() >= chance)
								continue;
							if (Hit(cast.Caster, x, y, pickPower, instant))
								break;
						}
					}
		}

		/// <summary>Diamond |dx| + |dy| up to <paramref name="r"/> (r = 2 gives 13 blocks).</summary>
		public static Point[] Diamond(int r) {
			var list = new System.Collections.Generic.List<Point>();
			for (int dx = -r; dx <= r; dx++)
				for (int dy = -r; dy <= r; dy++)
					if (Math.Abs(dx) + Math.Abs(dy) <= r)
						list.Add(new Point(dx, dy));
			return list.ToArray();
		}

		/// <summary>Horizontal strip of width 2 * <paramref name="half"/> + 1.</summary>
		public static Point[] Row(int half) {
			var list = new Point[2 * half + 1];
			for (int i = 0; i < list.Length; i++)
				list[i] = new Point(i - half, 0);
			return list;
		}

		/// <summary>
		/// Area digging is weaker: a block gets a pickaxe hit with chance = the cast's dig strength (Split x0.7, form Radius x0.75,
		/// rapid forms their per-hit share, sweeping forms x0.75) x 0.75 per effect Radius.
		/// Pick power is never cut because it decides which blocks can be dug at all (dungeon, temple), so weaker means rarer.
		/// </summary>
		public static float AreaHitChance(SpellCast cast, int effectRadius) =>
			MathHelper.Clamp(cast.DigChance * MathF.Pow(GlyphStats.RadiusDamage, effectRadius), 0.05f, 1f);
	}
}
