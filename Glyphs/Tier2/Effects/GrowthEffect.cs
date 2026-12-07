using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>
	/// Growth: around where the spell lands (3 tiles, +3 per Radius) saplings grow into trees, herbs ripen, bare dirt turns
	/// to grass and grass sprouts plants, spreading outwards over about a second.
	/// </summary>
	public class GrowthEffect : EffectGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 3;
		public override SpellTarget Targets => SpellTarget.Tile | SpellTarget.Point;
		public override AugmentStat AcceptedAugments => AugmentStat.Radius;
		public override int PlaceholderIcon => ItemID.Acorn;
		public override Color InkColor => new(110, 210, 90);
		public override InkStyle InkStyle => InkStyle.Nature;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Acorn, 10).AddIngredient(ItemID.JungleSpores, 5);

		public const int BaseTiles = 3;
		public const int TilesPerRadius = 3;

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) => Grow(cast, tile, stats);

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Grow(cast, world.ToTileCoordinates(), stats);

		/// <summary>
		/// Growth spreads out from the point instead of happening at once: each tile changes a moment after the one closer to the
		/// middle (<see cref="TicksPerTile"/> per tile of distance, with a little jitter), with a puff of green; saplings shoot
		/// up into trees last.
		/// </summary>
		void Grow(SpellCast cast, Point c, GlyphStats stats) {
			if (cast.Caster.whoAmI != Main.myPlayer || !cast.FirstTime(("growth", c)))
				return;
			int r = BaseTiles + TilesPerRadius * stats.Radius;
			int any = 0;
			for (int x = c.X - r; x <= c.X + r; x++)
				for (int y = c.Y - r; y <= c.Y + r; y++) {
					int d2 = (x - c.X) * (x - c.X) + (y - c.Y) * (y - c.Y);
					if (!WorldGen.InWorld(x, y, 10) || d2 > r * r || !CanGrow(x, y))
						continue;
					any++;
					int tx = x, ty = y;
					bool tree = Main.tile[x, y].TileType == TileID.Saplings;
					int delay = (int)(System.MathF.Sqrt(d2) * TicksPerTile) + Main.rand.Next(8) + (tree ? TreeDelay : 0);
					SpellScheduler.After(delay, () => {
						if (!CanGrow(tx, ty) || !GrowAt(tx, ty))
							return;
						var at = new Point(tx, ty).ToWorldCoordinates();
						InkPixels.Burst(at, tree ? 30 : 6, tree ? 3f : 1.6f, InkStyle, InkColor, -Vector2.UnitY, 1.8f, tree ? 34 : 22);
						if (tree)
							SoundEngine.PlaySound(SoundID.Grass with { Pitch = -0.3f }, at);
						if (Main.netMode == NetmodeID.MultiplayerClient)
							SendArea(tx - (tree ? 6 : 1), ty - (tree ? 30 : 1), tree ? 13 : 3, tree ? 32 : 3);   // trees grow upward, crowns and branches spread
					});
				}
			if (any == 0) {
				cast.Fizzle(this, c.ToWorldCoordinates());
				return;
			}
			SoundEngine.PlaySound(SoundID.Grass with { Pitch = 0.3f }, c.ToWorldCoordinates());
			InkPixels.Burst(c.ToWorldCoordinates(), 20 + 4 * r, 2f, InkStyle, InkColor, -Vector2.UnitY, 2.4f, 30);
		}

		/// <summary>Ticks per tile of distance from the middle before a tile grows.</summary>
		public const float TicksPerTile = 6f;

		/// <summary>Saplings wait this much longer than the grass around them.</summary>
		public const int TreeDelay = 20;

		/// <summary>Whether this tile has something to grow (the same cases as <see cref="GrowAt"/>, without changing it).</summary>
		static bool CanGrow(int x, int y) {
			var t = Main.tile[x, y];
			if (!t.HasTile)
				return false;
			return t.TileType switch {
				TileID.Saplings => Main.tile[x, y + 1].HasTile && Main.tile[x, y + 1].TileType != TileID.Saplings,
				TileID.ImmatureHerbs => true,
				TileID.Dirt => Exposed(x, y),
				TileID.Grass => !Main.tile[x, y - 1].HasTile,
				_ => false,
			};
		}

		/// <summary>Grows one tile; true if something changed.</summary>
		static bool GrowAt(int x, int y) {
			var t = Main.tile[x, y];
			if (!t.HasTile)
				return false;
			switch (t.TileType) {
				case TileID.Saplings:
					// only the bottom of the sapling grows
					if (Main.tile[x, y + 1].HasTile && Main.tile[x, y + 1].TileType != TileID.Saplings)
						return WorldGen.AttemptToGrowTreeFromSapling(x, y, y > Main.worldSurface);
					return false;
				case TileID.ImmatureHerbs:
					t.TileType = TileID.MatureHerbs;
					WorldGen.SquareTileFrame(x, y);
					return true;
				case TileID.Dirt:
					if (Exposed(x, y)) {
						t.TileType = TileID.Grass;
						WorldGen.SquareTileFrame(x, y);
						return true;
					}
					return false;
				case TileID.Grass:
					if (!Main.tile[x, y - 1].HasTile && Main.rand.NextBool(3))
						return WorldGen.PlaceTile(x, y - 1, TileID.Plants, mute: true, style: Main.rand.Next(6));
					return false;
			}
			return false;
		}

		/// <summary>Sends the area in squares of at most 10x10 (servers do not take one huge square from a client).</summary>
		static void SendArea(int x0, int y0, int w, int h) {
			for (int x = x0; x < x0 + w; x += 10)
				for (int y = y0; y < y0 + h; y += 10)
					NetMessage.SendTileSquare(-1, x, y, System.Math.Min(10, x0 + w - x), System.Math.Min(10, y0 + h - y));
		}

		static bool Exposed(int x, int y) =>
			!WorldGen.SolidTile(x, y - 1) || !WorldGen.SolidTile(x - 1, y) || !WorldGen.SolidTile(x + 1, y) || !WorldGen.SolidTile(x, y + 1);
	}
}
