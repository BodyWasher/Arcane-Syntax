using System.Collections.Generic;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneSyntax.Glyphs.Tier2.Effects.Beacon
{
	/// <summary>
	/// Beacon: a temporary spawn point where the spell lands (Self: at your feet) for 10 minutes (+5 per Extend). After the next
	/// death you come back there once instead of your bed or world spawn, which stay as they were, and the beacon is used up.
	/// One per character and world: a new one replaces the old.
	/// </summary>
	public class BeaconEffect : EffectGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 8;
		public override int CastWeight => 2;
		public override SpellTarget Targets => SpellTarget.Self | SpellTarget.Tile | SpellTarget.Point;
		public override AugmentStat AcceptedAugments => AugmentStat.Duration;
		public override int PlaceholderIcon => ItemID.RecallPotion;
		public override Color InkColor => new(120, 220, 255);
		public override InkStyle InkStyle => InkStyle.Wind;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.RecallPotion, 3).AddIngredient(ItemID.FallenStar, 2);

		public const int Minutes = 10, MinutesPerExtend = 5;

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) =>
			Set(cast, Placement.CenterBeside(cast, tile, 0).ToWorldCoordinates(), stats);

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Set(cast, world, stats);

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI == cast.Caster.whoAmI)
				Set(cast, target.Bottom - new Vector2(0f, 8f), stats);
		}

		void Set(SpellCast cast, Vector2 at, GlyphStats stats) {
			if (cast.Caster.whoAmI != Main.myPlayer || !cast.FirstTime(this))
				return;
			var bp = cast.Caster.GetModPlayer<BeaconPlayer>();
			bp.Portal = at;
			bp.TicksLeft = 60 * 60 * (Minutes + MinutesPerExtend * stats.Duration);
			SoundEngine.PlaySound(SoundID.Item6 with { Pitch = 0.4f, Volume = 0.7f }, at);
			InkPixels.Gather(at, 60f, 60, 18, InkStyle, InkColor);
		}
	}

	/// <summary>The character's beacon per world and the time it has left (both saved). Brings the player back there on the next respawn.</summary>
	public class BeaconPlayer : ModPlayer
	{
		readonly Dictionary<int, (Vector2 Pos, int Left)> beacons = new();

		public Vector2? Portal {
			get => beacons.TryGetValue(Main.worldID, out var b) && b.Left > 0 ? b.Pos : null;
			set {
				if (value is Vector2 v)
					beacons[Main.worldID] = (v, beacons.TryGetValue(Main.worldID, out var b) ? b.Left : 0);
				else
					beacons.Remove(Main.worldID);
			}
		}

		public int TicksLeft {
			get => beacons.TryGetValue(Main.worldID, out var b) ? b.Left : 0;
			set {
				if (beacons.TryGetValue(Main.worldID, out var b))
					beacons[Main.worldID] = (b.Pos, value);
			}
		}

		/// <summary>Set in <see cref="OnRespawn"/>, which the game calls just before it places the player at the spawn.</summary>
		bool respawned;

		public override void Load() {
			On_Player.Spawn_SetPosition += AfterSpawnAt;
			On_Player.Spawn_SetPositionAtWorldSpawn += AfterWorldSpawn;
		}

		static void AfterSpawnAt(On_Player.orig_Spawn_SetPosition orig, Player self, int floorX, int floorY) {
			orig(self, floorX, floorY);
			Placed(self);
		}

		static void AfterWorldSpawn(On_Player.orig_Spawn_SetPositionAtWorldSpawn orig, Player self) {
			orig(self);
			Placed(self);
		}

		/// <summary>
		/// The game has just put a respawning player at the bed or the world spawn: move him to the beacon right there, inside
		/// <c>Player.Spawn</c>, so the camera and the screen fade see only the beacon (no stop at the bed first).
		/// </summary>
		static void Placed(Player player) {
			if (player.whoAmI != Main.myPlayer || !player.TryGetModPlayer(out BeaconPlayer bp) || !bp.respawned)
				return;
			bp.respawned = false;
			bp.ToBeacon();
		}

		public override void PostUpdate() {
			if (Player.whoAmI != Main.myPlayer || !beacons.TryGetValue(Main.worldID, out var b))
				return;
			if (b.Left <= 1)
				beacons.Remove(Main.worldID);
			else
				beacons[Main.worldID] = (b.Pos, b.Left - 1);
		}

		public override void OnRespawn() {
			if (Player.whoAmI == Main.myPlayer)
				respawned = true;
		}

		/// <summary>Top-left where the player stands at the beacon (on its floor, or centred in the air); null if there is no beacon or the spot is blocked.</summary>
		public Vector2? Spot() {
			if (Portal is not Vector2 at)
				return null;
			var ground = BeaconLook.Ground(at);
			var pos = ground is Vector2 g ? g - new Vector2(Player.width / 2f, Player.height) : at - Player.Size / 2f;
			return Collision.SolidCollision(pos, Player.width, Player.height) ? null : pos;
		}

		/// <summary>Back at the beacon after a death, if the spot is free; the beacon is used up.</summary>
		void ToBeacon() {
			if (Spot() is not Vector2 pos)
				return;
			Player.position = pos;
			Player.oldPosition = pos;
			Portal = null;
			if (!Main.dedServ) {
				SoundEngine.PlaySound(SoundID.Item6 with { Pitch = 0.4f, Volume = 0.7f }, Player.Center);
				InkPixels.Burst(Player.Center, 30, 3f, InkStyle.Wind, new Color(120, 220, 255));
			}
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.PlayerControls, -1, -1, null, Player.whoAmI);
		}

		public override void SaveData(TagCompound tag) {
			var list = new List<TagCompound>();
			foreach (var (world, b) in beacons)
				list.Add(new TagCompound { ["world"] = world, ["pos"] = b.Pos, ["left"] = b.Left });
			tag["portals"] = list;
		}

		public override void LoadData(TagCompound tag) {
			beacons.Clear();
			foreach (var t in tag.GetList<TagCompound>("portals"))
				if (t.GetInt("left") > 0)   // saves from before the beacon was temporary have no time: dropped
					beacons[t.GetInt("world")] = (t.Get<Vector2>("pos"), t.GetInt("left"));
		}
	}

	/// <summary>
	/// The local player's beacon. On the ground (a block within 10 tiles below): a thick fountain of bright motes of every size
	/// rising at different speeds, and a soft beam of light up the middle that thins towards its top. In the air: motes burst
	/// from one point outwards along an ellipse.
	/// </summary>
	internal class BeaconLook : ModSystem
	{
		static readonly Color Ink = new(120, 220, 255);

		const int GroundSearch = 10;
		const float BeamHeight = 120f;

		/// <summary>Top of the first floor (block or platform) within 10 tiles under the point; null in the air.</summary>
		public static Vector2? Ground(Vector2 at) {
			var t = at.ToTileCoordinates();
			for (int y = t.Y; y <= t.Y + GroundSearch; y++) {
				if (!WorldGen.InWorld(t.X, y, 2))
					return null;
				var tile = Main.tile[t.X, y];
				if (tile.HasTile && !tile.IsActuated && (Main.tileSolid[tile.TileType] || Main.tileSolidTop[tile.TileType]))
					return new Vector2(at.X, y * 16f);
			}
			return null;
		}

		static Vector2? Visible(out Vector2? ground) {
			ground = null;
			if (Main.gameMenu || Main.dedServ || Main.LocalPlayer?.active != true)
				return null;
			if (Main.LocalPlayer.GetModPlayer<BeaconPlayer>().Portal is not Vector2 at)
				return null;
			if (Vector2.Distance(at, Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) / 2f) > 2200f)
				return null;
			ground = Ground(at);
			return at;
		}

		public override void PostUpdateEverything() {
			if (Visible(out var ground) is not Vector2 at || Main.gamePaused)
				return;
			if (ground is Vector2 g) {
				// small sparks live shorter: sizes 0.35-1 keep the fountain within the beam (about 60-120 px)
				for (int i = 0; i < 3; i++) {
					var from = g + new Vector2(Main.rand.NextFloat(-14f, 14f), -2f);
					float big = Main.rand.NextFloat();
					InkSparks.Spawn(from, new Vector2(Main.rand.NextFloat(-0.2f, 0.2f), -Main.rand.NextFloat(0.3f, 1.6f)),
						Color.Lerp(Ink, Color.White, Main.rand.NextFloat(0.5f)), 0.35f + 0.65f * big * big, InkSparks.Motion.Rise, glow: true);
				}
			}
			else {
				// an upright ellipse: the motes fly out further up and down than sideways
				for (int i = 0; i < 4; i++) {
					float a = Main.rand.NextFloat(MathHelper.TwoPi);
					float speed = Main.rand.NextFloat(2f, 4f);
					InkSparks.Spawn(at, new Vector2(System.MathF.Cos(a) * speed * 1.1f, System.MathF.Sin(a) * speed * 2.2f),
						Color.Lerp(Ink, Color.White, Main.rand.NextFloat(0.5f)), Main.rand.NextFloat(0.6f, 1.4f), InkSparks.Motion.Burst, glow: true);
				}
			}
		}

		public override void PostDrawTiles() {
			if (Visible(out var ground) is not Vector2 at)
				return;
			var sb = Main.spriteBatch;
			sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			float t = Main.GlobalTimeWrappedHourly;
			float flicker = 0.9f + 0.1f * System.MathF.Sin(t * 5f);
			if (ground is Vector2 g) {
				// the beam: stacked soft glows, wide and bright at the foot, thinning and fading to the top (soft edges, no hard quad)
				const int Steps = 28;
				for (int k = 0; k < Steps; k++) {
					float u = k / (float)(Steps - 1);
					var p = g - new Vector2(0f, u * BeamHeight);
					float w = 12f * System.MathF.Pow(1f - u, 0.8f) + 1.5f;
					float a = 0.22f * System.MathF.Pow(1f - u, 1.3f) * flicker;
					SoftGlow.DrawFlat(p, Ink * a, w, BeamHeight / Steps * 1.6f);
					SoftGlow.DrawFlat(p, Color.White * (a * 0.8f), w * 0.35f, BeamHeight / Steps * 1.4f);
				}
				SoftGlow.DrawFlat(g, Ink * (0.55f * flicker), 30f, 8f);
				SoftGlow.Draw(g - new Vector2(0f, 6f), Color.Lerp(Ink, Color.White, 0.5f) * (0.5f * flicker), 14f);
			}
			else {
				SoftGlow.Draw(at, Ink * (0.5f * flicker), 22f);
				SoftGlow.DrawFlat(at, Color.Lerp(Ink, Color.White, 0.6f) * (0.6f * flicker), 9f, 20f);
				SoftGlow.Draw(at, Color.White * (0.5f * flicker), 5f);
			}
			sb.End();
		}
	}
}
