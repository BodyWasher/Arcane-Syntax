using System.Collections.Generic;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Common
{
	/// <summary>
	/// Tiles a spell places for a while (Rope, Magic Platform): placed on the caster's client, removed without an item when
	/// time runs out or when a kind has too many. Like Ice: what is left when the world unloads stays.
	/// </summary>
	public static class TemporaryTiles
	{
		static readonly Dictionary<int, Queue<(Point, int)>> placed = new();

		/// <summary>Cells holding a temporary tile: they drop nothing when broken (no free ropes).</summary>
		/// <summary>The value is the placement id: a timer removes only its own placement, not a tile placed there later.</summary>
		static readonly Dictionary<Point, int> temporary = new();
		static int nextId;

		public static bool IsTemporary(int x, int y) => temporary.ContainsKey(new Point(x, y));

		/// <summary>Places one tile of <paramref name="type"/> (cutting grass), removed after <paramref name="ticks"/>.</summary>
		public static bool Place(int x, int y, int type, int ticks, int maxOfKind, int style = 0) {
			if (!WorldGen.InWorld(x, y, 2))
				return false;
			var t = Main.tile[x, y];
			if (t.HasTile) {
				if (!Main.tileCut[t.TileType])
					return false;
				WorldGen.KillTile(x, y);
				if (Main.tile[x, y].HasTile)
					return false;
			}
			if (!WorldGen.PlaceTile(x, y, type, mute: true, forced: true, style: style))
				return false;
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendTileSquare(-1, x, y);
			int id = ++nextId;
			if (!placed.TryGetValue(type, out var queue))
				placed[type] = queue = new Queue<(Point, int)>();
			queue.Enqueue((new Point(x, y), id));
			temporary[new Point(x, y)] = id;
			while (queue.Count > maxOfKind) {
				var (old, oldId) = queue.Dequeue();
				Remove(old.X, old.Y, type, oldId);
			}
			SpellScheduler.After(ticks, () => Remove(x, y, type, id));
			return true;
		}

		/// <summary>Removes the tile of placement <paramref name="id"/> if it is still there (no item drops); a tile placed in the cell since then stays.</summary>
		static void Remove(int x, int y, int type, int id) {
			var cell = new Point(x, y);
			if (!temporary.TryGetValue(cell, out int current) || current != id)
				return;
			temporary.Remove(cell);
			if (!WorldGen.InWorld(x, y))
				return;
			var t = Main.tile[x, y];
			if (!t.HasTile || t.TileType != type)
				return;
			WorldGen.KillTile(x, y, noItem: true);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, 4, x, y);
		}

		internal class TemporaryTilesCleanup : Terraria.ModLoader.ModSystem
		{
			public override void OnWorldUnload() {
				placed.Clear();
				temporary.Clear();
			}
		}

		internal class TemporaryTilesNoDrop : Terraria.ModLoader.GlobalTile
		{
			public override bool CanDrop(int i, int j, int type) => !IsTemporary(i, j);

			/// <summary>A player placed a real tile in the cell: it is no longer temporary.</summary>
			public override void PlaceInWorld(int i, int j, int type, Item item) => temporary.Remove(new Point(i, j));
		}
	}
}
