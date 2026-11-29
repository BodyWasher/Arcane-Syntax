using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArcaneSyntax.Items.Forge
{
	/// <summary>
	/// The Scribe's Desk: a 2x2 crafting station tile (32x34: the bottom 2 px overlap the floor, like vanilla 2x2
	/// stations). Blank glyph + essence -> glyph item. Unlike a work bench it is not a table: bottles, candles and the
	/// like cannot be placed on it (no tileTable or tileSolidTop).
	/// </summary>
	public class GlyphForgeTile : ModTile
	{
		public override void SetStaticDefaults() {
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false;
			Main.tileLighted[Type] = true;   // without this flag the game never calls ModifyLight
			TileID.Sets.DisableSmartCursor[Type] = true;

			TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 18 };
			TileObjectData.addTile(Type);

			AddMapEntry(new Color(140, 95, 55), CreateMapEntryName());
			DustType = DustID.WoodFurniture;
		}

		// Candle on the desk (16x17 art, x2): the flame is art pixels x 0-2, y 0-2 of the top-left tile, i.e. 0-6 px
		// in game; tip near (3, 0), core (3, 3). Only this tile lights and sparks.
		const float FlameX = 3f, FlameTipY = 0f, FlameCoreY = 3f;

		static bool IsCandleTile(int i, int j) {
			var t = Main.tile[i, j];
			return t.TileFrameX == 0 && t.TileFrameY == 0;
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b) {
			if (!IsCandleTile(i, j))
				return;
			// warm candle light with a slight flicker (vanilla candle colour 1 / 0.95 / 0.65)
			float flicker = 0.92f + 0.08f * (float)System.Math.Sin(Main.GlobalTimeWrappedHourly * 9f + i);
			r = 1f * flicker;
			g = 0.95f * flicker;
			b = 0.65f * flicker;
		}

		/// <summary>
		/// Sparks from the candle flame: rare dust rising from the origin tile, not while paused. Now and then a flame
		/// wisp, more rarely a spark that rises higher. Fire dust shrinks with its size, so it is made big and lives
		/// longer.
		/// </summary>
		public override void NearbyEffects(int i, int j, bool closer) {
			if (!IsCandleTile(i, j) || Main.gamePaused || Main.dedServ)
				return;
			if (Main.rand.NextFloat() < 0.3f) {
				var d = Dust.NewDustPerfect(new Vector2(i * 16 + FlameX + Main.rand.NextFloat(-1f, 1f), j * 16 + FlameCoreY),
					DustID.Torch, new Vector2(Main.rand.NextFloat(-0.15f, 0.15f), -Main.rand.NextFloat(0.3f, 0.7f)), 0, default,
					Main.rand.NextFloat(1.5f, 2.4f));
				d.noGravity = true;
				d.noLight = true;   // light already comes from ModifyLight
			}
			if (Main.rand.NextBool(15)) {
				var d = Dust.NewDustPerfect(new Vector2(i * 16 + FlameX, j * 16 + FlameTipY), DustID.Torch,
					new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), -Main.rand.NextFloat(0.9f, 1.4f)), 0, default, 1.35f);
				d.noGravity = true;
				d.noLight = true;
			}
		}

		public override void NumDust(int i, int j, bool fail, ref int num) => num = fail ? 1 : 3;

		/// <summary>RMB: open the best book in the inventory in scribe mode (scrolls).</summary>
		public override bool RightClick(int i, int j) {
			var player = Main.LocalPlayer;
			var books = player.GetModPlayer<Players.SpellbookPlayer>();
			if (books.BestBook is { } book)
				books.ScribeRequest = book;
			else
				CombatText.NewText(player.Hitbox, new Color(230, 110, 90),
					Terraria.Localization.Language.GetTextValue("Mods.ArcaneSyntax.Scroll.NeedBook"));
			return true;
		}

		public override void MouseOver(int i, int j) {
			var player = Main.LocalPlayer;
			player.noThrow = 2;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ModContent.ItemType<Scrolls.ScrollPaper>();
		}
	}
}
