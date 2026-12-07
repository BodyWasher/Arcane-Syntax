using System.Collections.Generic;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.Localization;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.ModLoader.Default;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace ArcaneSyntax.Glyphs.Tier2.Effects.Pylon
{
	/// <summary>
	/// Pylon: places the caster's own pearl pylon on the ground where the spell lands, a node of the vanilla map teleport
	/// network that needs no town NPCs and no biome. One per character and world: a new one removes the old. Only the first
	/// hit of a cast places it.
	/// </summary>
	public class PylonEffect : EffectGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 20;
		public override int CastWeight => 3;
		public override SpellTarget Targets => SpellTarget.Tile | SpellTarget.Point | SpellTarget.Self;
		public override int PlaceholderIcon => ItemID.TeleportationPylonPurity;
		public override Color InkColor => new(230, 215, 255);
		public override InkStyle InkStyle => InkStyle.Holy;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.TeleportationPotion, 3).AddIngredient(ItemID.Diamond, 3);

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) => Place(cast, tile);

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Place(cast, world.ToTileCoordinates());

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI == cast.Caster.whoAmI)
				Place(cast, target.Bottom.ToTileCoordinates());
		}

		void Place(SpellCast cast, Point near) {
			if (cast.Caster.whoAmI != Main.myPlayer || !cast.FirstTime(this))
				return;
			if (!FindGround(near, out var origin) || !Put(cast.Caster, origin)) {
				cast.Fizzle(this, near.ToWorldCoordinates());
				return;
			}
			var center = new Vector2(origin.X * 16 + 8, origin.Y * 16 - 24);
			SoundEngine.PlaySound(SoundID.Item6 with { Pitch = 0.2f }, center);
			InkPixels.Gather(center, 60f, 70, 20, InkStyle, InkColor);
		}

		/// <summary>
		/// The bottom-middle tile of a free 3x4 spot standing on solid ground, searched from <paramref name="near"/> up to 12 tiles
		/// down (a bolt in a wall searches from the cell in front of it).
		/// </summary>
		static bool FindGround(Point near, out Point origin) {
			origin = default;
			int startY = near.Y;
			while (startY > 10 && WorldGen.SolidTile(near.X, startY))
				startY--;
			for (int y = startY; y < startY + 12; y++) {
				if (!WorldGen.InWorld(near.X, y + 1, 10))
					return false;
				bool floor = true, room = true;
				for (int x = near.X - 1; x <= near.X + 1; x++) {
					floor &= Floor(x, y + 1);
					for (int k = 0; k < 4; k++) {
						var t = Main.tile[x, y - k];
						room &= !t.HasTile || Main.tileCut[t.TileType];
					}
				}
				if (floor && room) {
					origin = new Point(near.X, y);
					return true;
				}
				if (Floor(near.X, y + 1))
					return false;   // a floor without room: no spot
			}
			return false;
		}

		/// <summary>Something to stand a pylon on: a solid block, a platform or a solid-top tile (like vanilla pylons).</summary>
		static bool Floor(int x, int y) {
			var t = Main.tile[x, y];
			return WorldGen.SolidTile(x, y) || t.HasTile && !t.IsActuated && (TileID.Sets.Platforms[t.TileType] || Main.tileSolidTop[t.TileType]);
		}

		/// <summary>Places the pylon tile and its entity; removes the character's previous pylon in this world.</summary>
		static bool Put(Player player, Point origin) {
			int type = ModContent.TileType<PearlPylonTile>();
			for (int x = origin.X - 1; x <= origin.X + 1; x++)
				for (int k = 0; k < 4; k++)
					if (Main.tile[x, origin.Y - k].HasTile)
						WorldGen.KillTile(x, origin.Y - k);   // grass and flowers
			if (!WorldGen.PlaceObject(origin.X, origin.Y, type, mute: true))
				return false;
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendTileSquare(-1, origin.X - 1, origin.Y - 3, 3, 4);
			ModContent.GetInstance<PearlPylonEntity>().Hook_AfterPlacement(origin.X, origin.Y, type, 0, 1, 0);
			var pp = player.GetModPlayer<PylonPlayer>();
			if (pp.Pylon is Point old && old != new Point(origin.X - 1, origin.Y - 3))
				PylonPlayer.Remove(old);
			pp.Pylon = new Point(origin.X - 1, origin.Y - 3);
			return true;
		}
	}

	/// <summary>The character's pylon per world (top-left tile, saved by world id).</summary>
	public class PylonPlayer : ModPlayer
	{
		readonly Dictionary<int, Point> pylons = new();

		public Point? Pylon {
			get => pylons.TryGetValue(Main.worldID, out var p) ? p : null;
			set {
				if (value is Point v)
					pylons[Main.worldID] = v;
				else
					pylons.Remove(Main.worldID);
			}
		}

		/// <summary>Breaks the pylon at this top-left tile if it is still a pearl pylon.</summary>
		public static void Remove(Point topLeft) {
			if (!WorldGen.InWorld(topLeft.X, topLeft.Y, 2))
				return;
			var t = Main.tile[topLeft.X, topLeft.Y];
			if (!t.HasTile || t.TileType != ModContent.TileType<PearlPylonTile>())
				return;
			WorldGen.KillTile(topLeft.X, topLeft.Y, noItem: true);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, 4, topLeft.X, topLeft.Y);
		}

		public override void SaveData(TagCompound tag) {
			var list = new List<TagCompound>();
			foreach (var (world, pos) in pylons)
				list.Add(new TagCompound { ["world"] = world, ["x"] = pos.X, ["y"] = pos.Y });
			tag["pylons"] = list;
		}

		public override void LoadData(TagCompound tag) {
			pylons.Clear();
			foreach (var t in tag.GetList<TagCompound>("pylons"))
				pylons[t.GetInt("world")] = new Point(t.GetInt("x"), t.GetInt("y"));
		}
	}

	/// <summary>Tile entity that registers the pylon in the teleport network.</summary>
	public class PearlPylonEntity : TEModdedPylon { }

	/// <summary>
	/// The pearl pylon: the vanilla pylon base and crystal (placeholder, recoloured pearl when drawn), no NPC or biome
	/// requirement, any number in a world, drops nothing.
	/// </summary>
	public class PearlPylonTile : ModPylon
	{
		public static readonly Color Pearl = new(235, 225, 255);

		public override void SetStaticDefaults() {
			Main.tileLighted[Type] = true;
			Main.tileFrameImportant[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style3x4);
			TileObjectData.newTile.LavaDeath = false;
			// stands on blocks, platforms and solid tops, like the vanilla pylons
			TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.SolidSide | AnchorType.Table, 3, 0);
			TileObjectData.newTile.DrawYOffset = 2;
			TileObjectData.newTile.StyleHorizontal = true;
			var entity = ModContent.GetInstance<PearlPylonEntity>();
			TileObjectData.newTile.HookCheckIfCanPlace = new PlacementHook(entity.PlacementPreviewHook_CheckIfCanPlace, 1, 0, true);
			TileObjectData.newTile.HookPostPlaceMyPlayer = new PlacementHook(entity.Hook_AfterPlacement, -1, 0, false);
			TileObjectData.addTile(Type);
			TileID.Sets.InteractibleByNPCs[Type] = true;
			TileID.Sets.PreventsSandfall[Type] = true;
			TileID.Sets.AvoidedByMeteorLanding[Type] = true;
			AddToArray(ref TileID.Sets.CountsAsPylon);
			AddMapEntry(Pearl, Language.GetText("Mods.ArcaneSyntax.Glyphs.PylonEffect.DisplayName"));
		}

		public override bool CanPlacePylon() => true;

		public override NPCShop.Entry GetNPCShopEntry() => null;

		public override bool CanDrop(int i, int j) => false;

		public override void KillMultiTile(int i, int j, int frameX, int frameY) => ModContent.GetInstance<PearlPylonEntity>().Kill(i, j);

		public override bool ValidTeleportCheck_NPCCount(TeleportPylonInfo pylonInfo, int defaultNecessaryNPCCount) => true;

		public override bool ValidTeleportCheck_BiomeRequirements(TeleportPylonInfo pylonInfo, SceneMetrics sceneData) => true;

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b) {
			r = 0.6f;
			g = 0.55f;
			b = 0.75f;
		}

		/// <summary>The base is drawn by <see cref="PearlPylonCrystals"/> with the dye, not by the tile renderer.</summary>
		public override bool PreDraw(int i, int j, SpriteBatch spriteBatch) => false;

		/// <summary>The crystal is drawn by <see cref="PearlPylonCrystals"/> (its own batch, for the dye), not here.</summary>
		public override void SpecialDraw(int i, int j, SpriteBatch spriteBatch) { }

		public override void DrawMapIcon(ref MapOverlayDrawContext context, ref string mouseOverText, TeleportPylonInfo pylonInfo, bool isNearPylon, Color drawColor, float deselectedScale, float selectedScale) {
			var at = pylonInfo.PositionInTiles.ToVector2() + new Vector2(1.5f, 2f);
			var gem = MapGem.Frames();
			int frame = (int)(Main.GlobalTimeWrappedHourly * MapGem.Fps) % MapGem.Count;
			bool hover = context.Draw(gem, at, drawColor, new SpriteFrame((byte)MapGem.Count, 1, (byte)frame, 0), deselectedScale, selectedScale,
				Terraria.UI.Alignment.Center).IsMouseOver;
			var outline = ModContent.Request<Texture2D>("ArcaneSyntax/Glyphs/Tier2/Effects/Pylon/PearlPylonMapOutline").Value;
			context.Draw(outline, at, drawColor, new SpriteFrame(1, 1, 0, 0), deselectedScale, selectedScale, Terraria.UI.Alignment.Center);
			DefaultMapClickHandle(hover, pylonInfo, "Mods.ArcaneSyntax.Glyphs.PylonEffect.DisplayName", ref mouseOverText);
		}
	}

	/// <summary>
	/// The user's grey crystal bobbing above every pearl pylon on screen, coloured by the Shifting Pearlsands dye (shimmering
	/// pearl, like Rewind's afterimages). Drawn after the tiles in its own batch: the dye needs an immediate batch.
	/// </summary>
	public class PearlPylonCrystals : ModSystem
	{
		const int Frames = 8;

		public override void PostDrawTiles() {
			var tex = ModContent.Request<Texture2D>("ArcaneSyntax/Glyphs/Tier2/Effects/Pylon/PearlPylonCrystal").Value;
			var baseTex = ModContent.Request<Texture2D>("ArcaneSyntax/Glyphs/Tier2/Effects/Pylon/PearlPylonTile").Value;
			var shader = Terraria.Graphics.Shaders.GameShaders.Armor.GetShaderFromItemId(ItemID.ShiftingPearlSandsDye);
			var view = new Rectangle((int)Main.screenPosition.X - 64, (int)Main.screenPosition.Y - 96, Main.screenWidth + 128, Main.screenHeight + 192);
			var sb = Main.spriteBatch;
			bool begun = false;
			foreach (var entity in TileEntity.ByID.Values) {
				if (entity is not PearlPylonEntity)
					continue;
				var world = entity.Position.ToWorldCoordinates(24f, 64f);
				if (!view.Contains(world.ToPoint()))
					continue;
				if (!begun) {
					sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null,
						Main.GameViewMatrix.TransformationMatrix);
					begun = true;
				}
				int i = entity.Position.X, j = entity.Position.Y;
				// the base, 3x4 tiles of 16 px (18 px apart in the sheet), each lit by its own tile
				for (int x = 0; x < 3; x++)
					for (int y = 0; y < 4; y++) {
						var at = new Vector2((i + x) * 16, (j + y) * 16 + 2) - Main.screenPosition;
						var piece = new DrawData(baseTex, at, new Rectangle(x * 18, y * 18, 16, 16), Lighting.GetColor(i + x, j + y), 0f, Vector2.Zero, 1f, SpriteEffects.None);
						shader?.Apply(null, piece);
						piece.Draw(sb);
					}
				int frameY = (int)(Main.GameUpdateCount / 8 + i + j) % Frames;
				var frame = tex.Frame(1, Frames, 0, frameY);
				frame.Height -= 2;   // 2 px padding under each frame
				float bob = (float)System.Math.Sin(Main.GlobalTimeWrappedHourly * MathHelper.TwoPi / 5f) * 4f;
				var pos = world + new Vector2(0f, -40f + bob) - Main.screenPosition;
				var light = Color.Lerp(Lighting.GetColor(i + 1, j), Color.White, 0.8f);
				var data = new DrawData(tex, pos, frame, light, 0f, frame.Size() / 2f, 1f, SpriteEffects.None);
				shader?.Apply(null, data);
				data.Draw(sb);
			}
			if (begun)
				sb.End();
		}
	}

	/// <summary>
	/// The map icon's grey gem coloured on the CPU into a strip of frames with the pearl palette drifting across it: the map is drawn in a
	/// batch the mod does not own, so the dye shader cannot be used there. The black and white outline is a separate texture, never tinted.
	/// </summary>
	internal static class MapGem
	{
		public const int Count = 16;
		public const float Fps = 8f;
		static Texture2D strip;

		public static Texture2D Frames() {
			if (strip != null && !strip.IsDisposed)
				return strip;
			var src = ModContent.Request<Texture2D>("ArcaneSyntax/Glyphs/Tier2/Effects/Pylon/PearlPylonMapGem", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
			int w = src.Width, h = src.Height;
			var data = new Color[w * h];
			src.GetData(data);
			var outData = new Color[w * Count * h];
			for (int k = 0; k < Count; k++)
				for (int y = 0; y < h; y++)
					for (int x = 0; x < w; x++) {
						var c = data[y * w + x];
						if (c.A == 0)
							continue;
						float lum = (c.R + c.G + c.B) / (3f * 255f);
						// the palette runs diagonally across the gem and drifts with the frame; brightness keeps the drawn shading
						var tint = PearlInk.At(k / (float)Count + (x + y) * 0.02f + lum * 0.3f);
						outData[y * w * Count + k * w + x] = new Color(tint.ToVector3() * lum) * (c.A / 255f);
					}
			strip = new Texture2D(Main.graphics.GraphicsDevice, w * Count, h);
			strip.SetData(outData);
			return strip;
		}
	}
}
