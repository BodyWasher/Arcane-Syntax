using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Glyphs.Common;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Audio;

namespace ArcaneSyntax.Glyphs.Tier3.Effects
{
	/// <summary>Removes any liquid at the point; Radius makes a 3x3 / 5x5 square (pair to Water).</summary>
	public class EvaporateEffect : TerrainEffect
	{
		public override int Tier => 3;
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.SuperAbsorbantSponge;
		public override Color InkColor => new(210, 230, 240);
		public override InkStyle InkStyle => InkStyle.Water;
		public override AugmentStat AcceptedAugments => AugmentStat.Radius;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.SuperAbsorbantSponge);

		// liquid sits outside the solid block, so for a block the square is one step larger
		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) => Square(tile, stats.Radius + 1);

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Square(world.ToTileCoordinates(), stats.Radius);

		// a creature or player spans several cells: the square is one step larger, as for a block
		protected override void AtEntity(SpellCast cast, Rectangle box, GlyphStats stats, bool isPlayer) =>
			Square(box.Center.ToVector2().ToTileCoordinates(), stats.Radius + 1);

		static void Square(Point c, int r) {
			bool any = false;
			for (int x = c.X - r; x <= c.X + r; x++)
				for (int y = c.Y - r; y <= c.Y + r; y++) {
					if (!WorldGen.InWorld(x, y, 2))
						continue;
					var t = Main.tile[x, y];
					if (t.LiquidAmount == 0)
						continue;
					t.LiquidAmount = 0;
					WorldGen.SquareTileFrame(x, y);
					if (Main.netMode == NetmodeID.MultiplayerClient)
						NetMessage.sendWater(x, y);
					any = true;
					Dust.NewDust(new Vector2(x * 16, y * 16), 16, 16, DustID.Smoke, 0f, -1f, 120);
				}
			if (any)
				SoundEngine.PlaySound(SoundID.LiquidsWaterLava, c.ToWorldCoordinates());
		}
	}
}
