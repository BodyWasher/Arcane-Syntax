using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using ArcaneSyntax.Glyphs.Common;
using Terraria.Audio;

namespace ArcaneSyntax.Glyphs.Tier3.Effects
{
	/// <summary>
	/// Places a temporary magic ice block (like the Ice Rod) for 10 s: bridges, walls, plugging a passage. Radius makes a 3x3 / 5x5 square; empty cells only.
	/// Blocks not melted before leaving the world stay (the melt queue lives until exit).
	/// </summary>
	public class IceEffect : TerrainEffect
	{
		public override int Tier => 3;
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.IceRod;
		public override Color InkColor => new(160, 220, 255);
		public override InkStyle InkStyle => InkStyle.Frost;
		public override AugmentStat AcceptedAugments => AugmentStat.Radius | AugmentStat.Duration;

		public const int MeltTicks = 600;

		/// <summary>Extend: the ice lasts 5 s longer per stack.</summary>
		public const int MeltTicksPerExtend = 300;

		static int Melt(GlyphStats stats) => MeltTicks + MeltTicksPerExtend * stats.Duration;

		/// <summary>Maximum ice blocks from spells at once; a new one melts the oldest.</summary>
		public const int MaxBlocks = 100;

		static readonly System.Collections.Generic.Queue<Point> placed = new();

		public override void Unload() => placed.Clear();

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.IceRod);

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) =>
			Square(Placement.CenterBeside(cast, tile, stats.Radius), stats.Radius, Melt(stats));

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Square(world.ToTileCoordinates(), stats.Radius, Melt(stats));

		/// <summary>
		/// Creature: encases it with ice around its hitbox (Radius makes it thicker).
		/// Player: a platform under the feet, 3 blocks wide (+2 per Radius), for bridging mid-jump or mid-fall.
		/// </summary>
		protected override void AtEntity(SpellCast cast, Rectangle box, GlyphStats stats, bool isPlayer) {
			int ticks = Melt(stats);
			bool any = false;
			if (isPlayer) {
				var feet = UnderFeet(box);
				int half = 1 + stats.Radius;
				for (int x = feet.X - half; x <= feet.X + half; x++)
					any |= Place(x, feet.Y, ticks);
			}
			else {
				int left = box.Left / 16 - 1, right = (box.Right - 1) / 16 + 1, top = box.Top / 16 - 1, bottom = (box.Bottom - 1) / 16 + 1;
				for (int ring = 0; ring <= stats.Radius; ring++)
					for (int x = left - ring; x <= right + ring; x++)
						for (int y = top - ring; y <= bottom + ring; y++)
							if (x == left - ring || x == right + ring || y == top - ring || y == bottom + ring)
								any |= Place(x, y, ticks);
			}
			if (any)
				SoundEngine.PlaySound(SoundID.Item28, box.Center.ToVector2());
		}

		static void Square(Point c, int r, int ticks) {
			bool any = false;
			for (int x = c.X - r; x <= c.X + r; x++)
				for (int y = c.Y - r; y <= c.Y + r; y++)
					any |= Place(x, y, ticks);
			if (any)
				SoundEngine.PlaySound(SoundID.Item28, c.ToWorldCoordinates());
		}

		static bool Place(int x, int y, int meltTicks) {
			if (!WorldGen.InWorld(x, y, 2))
				return false;
			var t = Main.tile[x, y];
			if (t.HasTile) {
				if (!Main.tileCut[t.TileType])
					return false;
				WorldGen.KillTile(x, y);   // grass, flowers and vines are cut away
				if (Main.tile[x, y].HasTile)
					return false;
			}
			if (!WorldGen.PlaceTile(x, y, TileID.MagicalIceBlock, mute: true, forced: true))
				return false;
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendTileSquare(-1, x, y);
			placed.Enqueue(new Point(x, y));
			while (placed.Count > MaxBlocks) {
				var old = placed.Dequeue();
				Melt(old.X, old.Y);
			}
			SpellScheduler.After(meltTicks, () => Melt(x, y));
			return true;
		}

		static void Melt(int x, int y) {
			if (!WorldGen.InWorld(x, y))
				return;
			var t = Main.tile[x, y];
			if (!t.HasTile || t.TileType != TileID.MagicalIceBlock)
				return;
			WorldGen.KillTile(x, y, noItem: true);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, 4, x, y);   // 4 = break the tile without dropping an item
		}

		internal class IceWorldCleanup : Terraria.ModLoader.ModSystem
		{
			public override void OnWorldUnload() => placed.Clear();
		}
	}
}
