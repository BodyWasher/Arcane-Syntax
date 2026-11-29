using System.Collections.Generic;
using ArcaneSyntax.Core.Status;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Rewind
{
	/// <summary>Rewind on the player: records position and HP each tick (<see cref="HistoryTicks"/> back), then a freeze (<see cref="FreezeTicks"/>: the world and hero stand still)
	/// and a return (<see cref="RewindTicks"/>: the path played backwards on sineOut, invulnerable, world slowed 80%). Own player only.</summary>
	public class RewindPlayer : ModPlayer
	{
		public const int HistoryTicks = 180;
		public const int FreezeTicks = 30;
		public const int RewindTicks = 30;
		const int GhostLife = 40;
		const int MaxGhosts = 160;
		const int DarkIn = 6, DarkOut = 14;

		// history: ring buffer; allocated in Initialize because a field initializer would be shared by all players
		Vector2[] history;
		int[] lives;
		int head, count;

		Vector2[] path;
		int pathLen, startLife, targetLife;
		int freezeAt = -1, rewindAt = -1;
		Vector2 frozenAt;
		float ghostStep;
		int darkOut;

		public readonly struct Ghost
		{
			public readonly Vector2 Pos;
			public readonly int Dir, Born;
			public Ghost(Vector2 pos, int dir, int born) { Pos = pos; Dir = dir; Born = born; }
		}

		internal List<Ghost> ghosts;
		int clock;

		bool Freezing => freezeAt >= 0;

		public bool Rewinding => freezeAt >= 0 || rewindAt >= 0;

		/// <summary>World darkening 0-1 (fades in at the freeze, out after the end).</summary>
		public float Darkness => Freezing ? MathHelper.Clamp((freezeAt + 1) / (float)DarkIn, 0f, 1f) : rewindAt >= 0 ? 1f : darkOut / (float)DarkOut;

		public override void Initialize() {
			history = new Vector2[HistoryTicks];
			lives = new int[HistoryTicks];
			ghosts = new List<Ghost>();
			head = count = 0;
			freezeAt = rewindAt = -1;
		}

		/// <summary>Start a rewind; false if there is nothing to rewind (just spawned, dead, already running).</summary>
		public bool Start() {
			if (Rewinding || count < 10 || Player.dead)
				return false;
			pathLen = count;
			path = new Vector2[pathLen];
			float total = 0f;
			for (int i = 0; i < pathLen; i++) {
				path[i] = history[((head - 1 - i) % HistoryTicks + HistoryTicks) % HistoryTicks];
				if (i > 0)
					total += Vector2.Distance(path[i], path[i - 1]);
			}
			// afterimage step by path length: the whole path fits the cap
			ghostStep = System.Math.Max(8f, total / (MaxGhosts - 10));
			targetLife = lives[((head - pathLen) % HistoryTicks + HistoryTicks) % HistoryTicks];
			startLife = Player.statLife;
			count = 0;   // path played through: start over
			freezeAt = 0;
			frozenAt = Player.position;
			RewindTime.Begin(Player.Center, 4, 1f);
			if (Player.whoAmI == Main.myPlayer) {
				HitFx.Frame(Player.Center, 1f, -Vector2.UnitY);
				Shockwaves.Add(Player.Center, 0f, 1600f, 110f, 1.4f, 45);
			}
			SoundEngine.PlaySound(SoundID.Item8 with { Pitch = -0.6f, Volume = 0.9f }, Player.Center);
			SoundEngine.PlaySound(SoundID.Item25 with { Pitch = -0.7f, Volume = 0.6f }, Player.Center);
			for (int k = 0; k < 24; k++) {
				var dir = (MathHelper.TwoPi * k / 24f).ToRotationVector2();
				Core.Visuals.InkSparks.Spawn(Player.Center + dir * 12f, dir * Main.rand.NextFloat(4f, 8f), PearlInk.At(k / 24f), 1.4f, Core.Visuals.InkSparks.Motion.Float);
			}
			return true;
		}

		public override void SetControls() {
			if (Rewinding)
				Player.controlLeft = Player.controlRight = Player.controlUp = Player.controlDown = Player.controlJump = Player.controlUseItem = Player.controlHook = false;
		}

		public override void PreUpdateMovement() {
			if (Rewinding)
				Player.velocity = Vector2.Zero;
		}

		public override void PostUpdate() {
			clock++;
			if (ghosts.Count > 0)
				ghosts.RemoveAll(g => clock - g.Born > GhostLife);
			if (darkOut > 0)
				darkOut--;
			if (Player.dead) {
				count = 0;
				freezeAt = rewindAt = -1;
				return;
			}
			if (Freezing) {
				Hold();
				return;
			}
			if (rewindAt >= 0) {
				Step();
				return;
			}
			history[head] = Player.position;
			lives[head] = Player.statLife;
			head = (head + 1) % HistoryTicks;
			count = System.Math.Min(count + 1, HistoryTicks);
		}

		void Invulnerable() {
			Player.immune = true;
			Player.immuneNoBlink = true;
			Player.immuneTime = System.Math.Max(Player.immuneTime, 2);
			Player.fallStart = (int)(Player.position.Y / 16f);
		}

		/// <summary>Freeze frame: the hero and everything around stand still.</summary>
		void Hold() {
			Player.position = frozenAt;
			Player.velocity = Vector2.Zero;
			Invulnerable();
			RewindTime.Begin(Player.Center, 3, 1f);
			if (++freezeAt >= FreezeTicks) {
				freezeAt = -1;
				rewindAt = 0;
				SoundEngine.PlaySound(SoundID.Item163 with { Pitch = -0.4f, Volume = 0.6f }, Player.Center);
			}
		}

		/// <summary>Return step: along the path on sineOut, HP follows, invulnerable, afterimages along the whole segment.</summary>
		void Step() {
			rewindAt++;
			float u = rewindAt / (float)RewindTicks;
			float e = Easing.Get("sineOut", u);
			float at = e * (pathLen - 1);
			int i = (int)at;
			var pos = i >= pathLen - 1 ? path[pathLen - 1] : Vector2.Lerp(path[i], path[i + 1], at - i);
			var was = Player.position;
			Player.position = pos;
			Player.velocity = Vector2.Zero;
			if (System.Math.Abs(pos.X - was.X) > 0.5f)
				Player.direction = pos.X > was.X ? 1 : -1;
			Invulnerable();
			Player.statLife = System.Math.Clamp((int)MathHelper.Lerp(startLife, targetLife, e), 1, Player.statLifeMax2);
			RewindTime.Begin(Player.Center, 4, RewindTime.Slow);
			// afterimages along the segment covered this tick (the step is chosen by path length, so the whole path is covered)
			float step = Vector2.Distance(was, pos);
			int n = System.Math.Max(1, (int)(step / ghostStep));
			for (int k = 1; k <= n && ghosts.Count < MaxGhosts; k++)
				ghosts.Add(new Ghost(Vector2.Lerp(was, pos, k / (float)n), Player.direction, clock));
			if (rewindAt >= RewindTicks)
				Finish();
		}

		void Finish() {
			rewindAt = -1;
			darkOut = DarkOut;
			ghosts.Add(new Ghost(Player.position, Player.direction, clock));
			Player.immuneTime = System.Math.Max(Player.immuneTime, 20);
			Player.immuneNoBlink = false;
			Player.AddBuff(ModContent.BuffType<RewindSpent>(), RewindSpent.Ticks);
			int diff = Player.statLife - startLife;
			if (diff != 0)
				CombatText.NewText(Player.Hitbox, diff > 0 ? CombatText.HealLife : CombatText.DamagedFriendly, System.Math.Abs(diff), diff > 0);
			SoundEngine.PlaySound(SoundID.Item29 with { Pitch = 0.4f, Volume = 0.8f }, Player.Center);
			if (Player.whoAmI == Main.myPlayer)
				Shockwaves.Add(Player.Center, 0f, 260f, 40f, 0.6f, 20);
			for (int k = 0; k < 36; k++) {
				var dir = (MathHelper.TwoPi * k / 36f).ToRotationVector2();
				Core.Visuals.InkSparks.Spawn(Player.Center + dir * 10f, dir * Main.rand.NextFloat(3f, 6f), PearlInk.At(k / 36f), 1.3f, Core.Visuals.InkSparks.Motion.Float);
			}
		}

		/// <summary>Draw afterimages: the vanilla shadow of the player with pearl dye, more transparent with age.</summary>
		internal void DrawGhosts() {
			if (ghosts.Count == 0)
				return;
			int dye = GameShaders.Armor.GetShaderIdFromItemId(ItemID.ShiftingPearlSandsDye);
			var saved = Dyes.Save(Player);
			Dyes.All(Player, dye);
			int dir = Player.direction;
			try {
				foreach (var g in ghosts) {
					float age = (clock - g.Born) / (float)GhostLife;
					SoftGlow.Draw(g.Pos + Player.Size / 2f, PearlInk.At(g.Born * 0.03f) * (0.35f * (1f - age)), 26f);
					Player.direction = g.Dir;
					Main.PlayerRenderer.DrawPlayer(Main.Camera, Player, g.Pos, 0f, Vector2.Zero, MathHelper.Lerp(0.35f, 0.95f, age), 1f);
				}
			}
			finally {
				Player.direction = dir;
				Dyes.Restore(Player, saved);
			}
		}

		/// <summary>Swap the player's armor dyes while drawing afterimages, then restore them.</summary>
		static class Dyes
		{
			public static int[] Save(Player p) => new[] { p.cHead, p.cBody, p.cLegs, p.cHandOn, p.cHandOff, p.cBack, p.cFront, p.cShoe, p.cWaist, p.cShield, p.cNeck, p.cFace, p.cBalloon, p.cWings };

			public static void All(Player p, int v) =>
				Restore(p, new[] { v, v, v, v, v, v, v, v, v, v, v, v, v, v });

			public static void Restore(Player p, int[] s) {
				p.cHead = s[0]; p.cBody = s[1]; p.cLegs = s[2]; p.cHandOn = s[3]; p.cHandOff = s[4]; p.cBack = s[5]; p.cFront = s[6];
				p.cShoe = s[7]; p.cWaist = s[8]; p.cShield = s[9]; p.cNeck = s[10]; p.cFace = s[11]; p.cBalloon = s[12]; p.cWings = s[13];
			}
		}
	}

	/// <summary>Slows time around the player during Rewind: nearby creatures slowed 80% (<see cref="SlowedNPC"/>, bosses half as much),
	/// hostile projectiles rolled back 80% of their path each tick; also draws the darkening and afterimages before players.</summary>
	public class RewindTime : GlobalProjectile
	{
		public const float Slow = 0.8f;
		public const float RangeTiles = 60f;

		static Vector2 center;
		static int ticksLeft;
		static uint lastTick;
		static float slow = Slow;

		/// <summary>Slow everything around by <paramref name="factor"/> (1 = frozen: creatures held, projectiles stopped).</summary>
		public override void Load() => Core.Net.SpellNet.Register(nameof(RewindTime), r => {
			var at = Core.Net.SpellNet.ReadVector(r);
			int ticks = r.ReadByte();
			float factor = r.ReadSingle();
			Begin(at, ticks, factor);
		});

		public static void Begin(Vector2 at, int ticks, float factor) {
			Core.Net.SpellNet.Send(nameof(RewindTime), w => {
				Core.Net.SpellNet.WriteVector(w, at);
				w.Write((byte)ticks);
				w.Write(factor);
			});
			center = at;
			slow = factor;
			ticksLeft = System.Math.Max(ticksLeft, ticks);
			lastTick = Main.GameUpdateCount;
			foreach (var npc in Main.ActiveNPCs)
				if (!npc.friendly && Vector2.Distance(npc.Center, at) < RangeTiles * 16f)
					SlowedNPC.Local(npc, factor, 3, new Color(205, 190, 255));
		}

		static bool Active => ticksLeft > 0 && Main.GameUpdateCount - lastTick <= (uint)ticksLeft;

		public static void Reset() {
			ticksLeft = 0;
			lastTick = 0;
		}

		public override void PostAI(Projectile projectile) {
			if (Active && projectile.hostile && Vector2.Distance(projectile.Center, center) < RangeTiles * 16f)
				projectile.position -= projectile.velocity * slow;
		}
	}

	internal class RewindDrawSystem : ModSystem
	{
		public override void Load() => On_Main.DrawPlayers_AfterProjectiles += DrawBeforePlayers;

		public override void OnWorldUnload() => RewindTime.Reset();

		public override void Unload() => RewindTime.Reset();

		static void DrawBeforePlayers(On_Main.orig_DrawPlayers_AfterProjectiles orig, Main self) {
			if (!Main.gameMenu && Main.LocalPlayer?.active == true) {
				var rp = Main.LocalPlayer.GetModPlayer<RewindPlayer>();
				float dark = rp.Darkness;
				if (dark > 0f) {
					var sb = Main.spriteBatch;
					sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);
					sb.Draw(TextureAssets.MagicPixel.Value, new Rectangle(0, 0, Main.screenWidth, Main.screenHeight), new Color(10, 6, 24) * (0.62f * dark));
					sb.End();
				}
				if (rp.ghosts != null && rp.ghosts.Count > 0) {
					var sb = Main.spriteBatch;
					sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.Camera.Sampler, DepthStencilState.None, Main.Camera.Rasterizer, null, Main.Camera.GameViewMatrix.TransformationMatrix);
					rp.DrawGhosts();
					sb.End();
				}
			}
			orig(self);
		}
	}
}
