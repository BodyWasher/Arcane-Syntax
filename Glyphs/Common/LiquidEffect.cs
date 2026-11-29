using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Common
{
	/// <summary>
	/// Base for liquid glyphs (Water, Lava): places one full liquid cell like a bucket, beside the hit block on the caster's side (<see cref="Placement"/>).
	/// Never replaces another liquid; Radius makes a square. At most <see cref="MaxCellsPerCast"/> cells per cast, shared by all Spores, Split and Lightning parts.
	/// </summary>
	public abstract class LiquidEffect : TerrainEffect
	{
		public override int Tier => 2;
		public override AugmentStat AcceptedAugments => AugmentStat.Radius;

		/// <summary>Which liquid (LiquidID).</summary>
		protected abstract int Liquid { get; }

		/// <summary>Sound played when the liquid is placed.</summary>
		protected virtual SoundStyle Sound => SoundID.SplashWeak;

		public const int MaxCellsPerCast = 25;

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) =>
			Square(cast, Placement.CenterBeside(cast, tile, stats.Radius), stats.Radius);

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Square(cast, world.ToTileCoordinates(), stats.Radius);

		void Square(SpellCast cast, Point c, int r) {
			bool any = false;
			for (int x = c.X - r; x <= c.X + r; x++)
				for (int y = c.Y - r; y <= c.Y + r; y++)
					if (CanPlace(x, y) && cast.TakeBudget(this, MaxCellsPerCast))
						any |= Place(x, y);
			if (any)
				SoundEngine.PlaySound(Sound, c.ToWorldCoordinates());
		}

		bool CanPlace(int x, int y) {
			if (!WorldGen.InWorld(x, y, 2) || WorldGen.SolidTile(x, y))
				return false;
			var t = Main.tile[x, y];
			return t.LiquidAmount == 0 || t.LiquidType == Liquid;
		}

		bool Place(int x, int y) {
			var t = Main.tile[x, y];
			t.LiquidType = Liquid;
			t.LiquidAmount = byte.MaxValue;
			WorldGen.SquareTileFrame(x, y);
			Terraria.Liquid.AddWater(x, y);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.sendWater(x, y);
			return true;
		}
	}
}
