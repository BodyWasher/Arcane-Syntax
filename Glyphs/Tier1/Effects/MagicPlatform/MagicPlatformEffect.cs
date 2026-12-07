using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.MagicPlatform
{
	/// <summary>
	/// Magic Platform: a row of glowing platforms you can stand on, 5 wide (+2 per Radius), for 30 s (+10 s per Extend).
	/// On self: under the caster's feet. Drops nothing when broken.
	/// </summary>
	public class MagicPlatformEffect : EffectGlyph
	{
		public override int ManaCost => 2;
		public override SpellTarget Targets => SpellTarget.Tile | SpellTarget.Point | SpellTarget.Self;
		public override AugmentStat AcceptedAugments => AugmentStat.Radius | AugmentStat.Duration;
		public override int PlaceholderIcon => ItemID.WoodPlatform;
		public override Color InkColor => new(190, 170, 255);
		public override InkStyle InkStyle => InkStyle.Arcane;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.WoodPlatform, 50).AddIngredient(ItemID.FallenStar);

		public const int BaseWidth = 5;
		public const int Seconds = 30;
		public const int SecondsPerExtend = 10;
		public const int MaxTiles = 150;

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) => Row(cast, Placement.CenterBeside(cast, tile, 0), stats);

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Row(cast, world.ToTileCoordinates(), stats);

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI == cast.Caster.whoAmI)
				Row(cast, (target.Bottom + new Vector2(0f, 8f)).ToTileCoordinates(), stats);
		}

		void Row(SpellCast cast, Point c, GlyphStats stats) {
			if (cast.Caster.whoAmI != Main.myPlayer)
				return;
			int half = (BaseWidth + 2 * stats.Radius) / 2;
			int ticks = 60 * (Seconds + SecondsPerExtend * stats.Duration);
			int type = ModContent.TileType<MagicPlatformTile>();
			bool any = false;
			for (int x = c.X - half; x <= c.X + half; x++)
				if (WorldGen.InWorld(x, c.Y, 2) && !WorldGen.SolidTile(x, c.Y) && TemporaryTiles.Place(x, c.Y, type, ticks, MaxTiles)) {
					any = true;
					InkSparks.Spawn(new Point(x, c.Y).ToWorldCoordinates(8f, 2f), new Vector2(0f, -0.8f), InkColor, 0.8f, InkSparks.Motion.Float, glow: true);
				}
			if (!any) {
				cast.Fizzle(this, c.ToWorldCoordinates());
				return;
			}
			for (int x = c.X - half; x <= c.X + half; x++)
				WorldGen.SquareTileFrame(x, c.Y);
			SoundEngine.PlaySound(SoundID.Item25 with { Pitch = 0.3f, Volume = 0.6f }, c.ToWorldCoordinates());
		}
	}

	/// <summary>The platform tile: the vanilla wood platform shape drawn as glowing violet glass; drops nothing.</summary>
	public class MagicPlatformTile : ModTile
	{
		public override string Texture => "Terraria/Images/Tiles_" + TileID.Platforms;

		public override void SetStaticDefaults() {
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileTable[Type] = true;
			Main.tileSolidTop[Type] = true;
			Main.tileSolid[Type] = true;
			Main.tileLighted[Type] = true;
			TileID.Sets.Platforms[Type] = true;
			TileID.Sets.DisableSmartCursor[Type] = true;
			AdjTiles = new int[] { TileID.Platforms };
			TileObjectData.newTile.CoordinateHeights = new[] { 16 };
			TileObjectData.newTile.CoordinateWidth = 16;
			TileObjectData.newTile.CoordinatePadding = 2;
			TileObjectData.newTile.StyleHorizontal = true;
			TileObjectData.newTile.StyleMultiplier = 27;
			TileObjectData.newTile.StyleWrapLimit = 27;
			TileObjectData.newTile.UsesCustomCanPlace = false;
			TileObjectData.newTile.LavaDeath = false;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(170, 150, 240));
			DustType = DustID.PurpleTorch;
		}

		public override bool CanDrop(int i, int j) => false;

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b) {
			r = 0.25f;
			g = 0.2f;
			b = 0.45f;
		}

		public override bool PreDraw(int i, int j, SpriteBatch spriteBatch) {
			var t = Main.tile[i, j];
			var zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
			var pos = new Vector2(i * 16, j * 16) - Main.screenPosition + zero;
			var frame = new Rectangle(t.TileFrameX, t.TileFrameY % 18, 16, 16);
			float pulse = 0.85f + 0.15f * (float)System.Math.Sin(Main.GlobalTimeWrappedHourly * 3f + i * 0.6f);
			spriteBatch.Draw(TextureAssets.Tile[Type].Value, pos, frame, new Color(200, 180, 255) * pulse);
			return false;
		}
	}
}
