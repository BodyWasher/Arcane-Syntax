using System.Collections.Generic;
using ArcaneSyntax.Core.Net;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Levitation
{
	/// <summary>Levitation on a creature: lift, hover, slam and landing. The slam is moved by hand so flyers and walkers both land on the first surface below, platforms included.
	/// Runs on every client (SpellNet); damage comes from the caster only.</summary>
	public class LevitatedNPC : GlobalNPC
	{
		public const int LiftTicks = 40;
		public const int SlamTicks = 45;
		const float SlamSpeed = 28f;
		const int BoomEvery = 4, BoomLife = 10, LandLife = 16;   // slam ring interval and lifetime, landing ring lifetime
		static readonly Color Ink = new(185, 140, 255);

		enum Phase { None, Lift, Hang, Slam }

		Phase phase;
		int t, hang, damage;
		int skipRow = -1;   // platform right under the feet at the slam start: punched through, like Plummet
		float lift;
		SpellCast cast;
		List<(Vector2 At, float Width, int Age)> booms;   // allocated in Start: a field initializer would be shared by all NPCs
		Vector2 landAt;
		float landWidth;
		int landAge = LandLife;

		public override bool InstancePerEntity => true;

		public override void Load() => SpellNet.Register(nameof(LevitatedNPC), r => {
			var npc = r.ReadNpc();
			float lift = r.ReadSingle();
			int hang = r.ReadInt32();
			if (npc != null)
				Start(npc, null, 0, lift, hang);
		});

		public static void Start(NPC npc, SpellCast cast, int damage, float liftPx, int hangTicks) {
			var l = npc.GetGlobalNPC<LevitatedNPC>();
			if (l.phase != Phase.None)
				return;   // a repeat during the animation does not restart it
			SpellNet.Send(nameof(LevitatedNPC), w => {
				w.WriteNpc(npc);
				w.Write(liftPx);
				w.Write(hangTicks);
			});
			using var synced = Core.Net.FxMirror.Pause();   // every client runs Start itself
			l.phase = Phase.Lift;
			l.t = 0;
			l.cast = cast;
			l.damage = damage;
			l.lift = liftPx;
			l.hang = hangTicks;
			l.booms ??= new List<(Vector2, float, int)>();
			SoundEngine.PlaySound(SoundID.Item8 with { Pitch = 0.4f, Volume = 0.6f, MaxInstances = 3 }, npc.Center);
		}

		public override void PostAI(NPC npc) {
			if (booms != null)
				for (int i = booms.Count - 1; i >= 0; i--) {
					var b = booms[i];
					if (++b.Age >= BoomLife)
						booms.RemoveAt(i);
					else
						booms[i] = b;
				}
			if (landAge < LandLife)
				landAge++;
			if (phase == Phase.None)
				return;
			t++;
			switch (phase) {
				case Phase.Lift: {
					// speed 2*lift/T at the start, zero at the end: the sum is exactly lift
					float v = 2f * lift / LiftTicks * (1f - t / (float)LiftTicks);
					npc.velocity = new Vector2(npc.velocity.X * 0.85f, -v);
					if (t >= LiftTicks)
						Next(Phase.Hang);
					break;
				}
				case Phase.Hang:
					npc.velocity = new Vector2(npc.velocity.X * 0.8f, 0.25f * System.MathF.Sin(t * 0.25f));
					if (t >= hang) {
						Next(Phase.Slam);
						skipRow = Common.Slam.PlatformUnder(npc);
						SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.7f, Volume = 0.9f }, npc.Center);
					}
					break;
				case Phase.Slam:
					Slam(npc);
					break;
			}
			if (!Main.dedServ && phase is Phase.Lift or Phase.Hang && Main.rand.NextBool(2)) {
				Core.Visuals.InkSparks.Spawn(new Vector2(npc.position.X + Main.rand.NextFloat(npc.width), npc.Bottom.Y - 6f + Main.rand.NextFloat(6f)),
					new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), -1.5f + Main.rand.NextFloat(-2f, 2f)), Ink, 0.9f);
			}
		}

		/// <summary>Slam step: move down by hand and look for the first surface (block or platform) below.</summary>
		void Slam(NPC npc) {
			// shared slam (Glyphs/Common/Slam): flyers also hit the nearest surface
			if (Common.Slam.Step(npc, SlamSpeed, skipRow)) {
				Land(npc);
				return;
			}
			if (!Main.dedServ) {
				if (t % BoomEvery == 1)
					booms.Add((npc.Bottom, npc.width * 0.7f + 16f, 0));
				for (int i = 0; i < 2; i++) {
					Core.Visuals.InkSparks.SpawnIn(npc.position, npc.width, npc.height, new Vector2(0f, -4f), Ink, 1.2f, Core.Visuals.InkSparks.Motion.Float);
				}
			}
			if (t >= SlamTicks)
				Land(npc);
		}

		void Next(Phase p) {
			phase = p;
			t = 0;
		}

		void Land(NPC npc) {
			phase = Phase.None;
			npc.velocity = Vector2.Zero;
			if (Main.netMode == NetmodeID.Server)
				npc.netUpdate = true;
			landAt = npc.Bottom;
			landWidth = npc.width * 0.8f + 24f;
			landAge = 0;
			SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.6f, Volume = 0.8f }, npc.Bottom);
			SoundEngine.PlaySound(SoundID.Item62 with { Pitch = -0.3f, Volume = 0.5f }, npc.Bottom);
			if (!Main.dedServ) {
				for (int i = 0; i < 46; i++) {
					Core.Visuals.InkSparks.Spawn(npc.Bottom + new Vector2(Main.rand.NextFloat(-npc.width, npc.width) * 0.6f, -2f), new Vector2(Main.rand.NextFloat(-7f, 7f), -Main.rand.NextFloat(1f, 5f)), Main.rand.NextBool(3) ? Color.White : Ink, 1.3f, Core.Visuals.InkSparks.Motion.Float);
				}
				// impact dust in the Levitation color, not gray
				for (int i = 0; i < 22; i++) {
					Core.Visuals.InkSparks.SpawnIn(npc.BottomLeft - new Vector2(8f, 6f), npc.width + 16, 6, new Vector2(Main.rand.NextFloat(-4f, 4f), -1.5f), Color.Lerp(Ink, new Color(90, 60, 170), Main.rand.NextFloat()) * 0.76f, 1.4f, Main.rand.NextBool() ? Core.Visuals.InkSparks.Motion.Float : Core.Visuals.InkSparks.Motion.Fall);
				}
				if (Vector2.Distance(Main.LocalPlayer.Center, npc.Center) < 1000f)
					Main.instance.CameraModifiers.Add(new PunchCameraModifier(npc.Bottom, Vector2.UnitY, 6f, 9f, 14, 1000f, "ArcaneSyntax/Levitation"));
			}
			if (cast != null && cast.Caster.whoAmI == Main.myPlayer && SpellCast.CanTarget(npc))
				cast.Strike(npc, damage, 0f);
			cast = null;
		}

		public override void DrawEffects(NPC npc, ref Color drawColor) {
			if (phase != Phase.None)
				drawColor = Color.Lerp(drawColor, Ink.MultiplyRGB(drawColor), 0.3f);
		}

		/// <summary>Rings under the feet: ellipses of short strokes (crisp layered lines, not a blurry texture). Three rings rise, narrow and fade;
		/// the far halves are drawn before the creature, the near halves after.</summary>
		void FeetRings(NPC npc, Strokes.Half half) {
			var feet = new Vector2(npc.Center.X, npc.Bottom.Y + npc.gfxOffY);
			float w = npc.width * 0.6f + 14f;
			float time = (float)Main.timeForVisualEffects;
			for (int i = 0; i < 3; i++) {
				float p = (time * 0.022f + i / 3f) % 1f;
				float a = System.MathF.Sin(System.MathF.Min(1f, p * 6f) * MathHelper.PiOver2) * System.MathF.Pow(1f - p, 3.5f);   // quick fade-in, gone well before the top
				var c = feet + new Vector2(0f, 4f - p * 30f);
				float rx = w * (1.05f - 0.35f * p);
				Strokes.Ellipse(c, rx * 1.04f, Strokes.Light(Ink, 0.22f * a), 5f, 0.26f, half);
				Strokes.Ellipse(c, rx, Strokes.Light(Color.Lerp(Color.White, Ink, p), 0.9f * a), 2f - p, 0.26f, half);
			}
		}

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
			if (npc.IsABestiaryIconDummy)
				return true;
			if (phase is Phase.Lift or Phase.Hang) {
				FeetRings(npc, Strokes.Half.Back);
				SoftGlow.Draw(new Vector2(npc.Center.X, npc.Bottom.Y + 4f), Ink * 0.25f, npc.width * 0.6f + 12f);
			}
			else if (phase == Phase.Slam) {
				// trail: a soft column up behind the creature, brighter near it, with a thin white core
				var top = npc.Center - new Vector2(0f, 260f);
				Strokes.Beam(top, npc.Center, Strokes.Light(Ink, 0.55f), npc.width * 1.1f + 16f, 200f, 10f);
				Strokes.Beam(npc.Center - new Vector2(0f, 180f), npc.Center, Strokes.Light(Color.Lerp(Ink, Color.White, 0.6f), 0.7f), npc.width * 0.45f + 6f, 140f, 8f);
				Strokes.Beam(npc.Center - new Vector2(0f, 120f), npc.Center, Strokes.Light(Color.White, 0.85f), 4f, 90f, 6f);
			}
			return true;
		}

		public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
			if (npc.IsABestiaryIconDummy)
				return;
			if (phase is Phase.Lift or Phase.Hang) {
				FeetRings(npc, Strokes.Half.Front);
				SoftGlow.Draw(npc.Center, Ink * 0.12f, npc.width * 0.8f + 10f);
			}
			// sound barrier: rings stay behind in the air, spread and fade; fresh ones are white and thicker
			if (booms != null)
				foreach (var b in booms) {
					float p = b.Age / (float)BoomLife;
					float e = 1f - (1f - p) * (1f - p);
					float rx = b.Width * (0.8f + 1.1f * e);
					Strokes.Ellipse(b.At, rx * 1.05f, Strokes.Light(Ink, 0.2f * (1f - p)), 6f, 0.3f);
					Strokes.Ellipse(b.At, rx, Strokes.Light(Color.Lerp(Color.White, Ink, p), 0.85f * (1f - p) * (1f - p)), 1f + 2.5f * (1f - p), 0.3f);
				}
			// landing: flash and star, short light column, two ground waves (fast white, slower colored)
			if (landAge < LandLife) {
				float e = landAge / (float)LandLife;
				float flash = 1f - MathHelper.Clamp(e / 0.3f, 0f, 1f);
				if (flash > 0f) {
					SoftGlow.Draw(landAt - new Vector2(0f, 10f), Color.White * (0.7f * flash), landWidth * 1.2f * (0.6f + 0.4f * flash));
					Strokes.Star(landAt - new Vector2(0f, 8f), landWidth * 1.4f * flash, Ink, flash);
				}
				float pillar = MathHelper.Clamp(e * 4f, 0f, 1f) * (1f - MathHelper.Clamp((e - 0.25f) / 0.5f, 0f, 1f));
				if (pillar > 0f) {
					float h = 150f * (0.4f + 0.6f * MathHelper.Clamp(e * 3f, 0f, 1f));
					Strokes.Beam(landAt - new Vector2(0f, h), landAt, Strokes.Light(Ink, 0.5f * pillar), landWidth * 0.9f, h * 0.75f, 10f);
					Strokes.Beam(landAt - new Vector2(0f, h * 0.7f), landAt, Strokes.Light(Color.White, 0.7f * pillar), 5f, h * 0.5f, 8f);
				}
				float w1 = 1f - (1f - e) * (1f - e) * (1f - e);
				Strokes.Ellipse(landAt, landWidth * (0.5f + 3f * w1), Strokes.Light(Color.Lerp(Color.White, Ink, w1), (1f - e) * (1f - e)), 1f + 5f * (1f - e));
				float e2 = MathHelper.Clamp(e * 1.6f, 0f, 1f);
				Strokes.Ellipse(landAt, landWidth * (0.3f + 1.7f * (1f - (1f - e2) * (1f - e2))), Strokes.Light(Ink, 0.7f * (1f - e2)), 2f + 3f * (1f - e));
			}
		}
	}

	/// <summary>Levitation on self: lift and hover, then a normal fall without fall damage.</summary>
	public class LevitatedPlayer : ModPlayer
	{
		int t, hang;
		float lift;

		public override void Load() => SpellNet.Register(nameof(LevitatedPlayer), r => {
			int who = r.ReadByte();
			float lift = r.ReadSingle();
			int hang = r.ReadInt32();
			if (who < Main.maxPlayers && Main.player[who].active)
				Main.player[who].GetModPlayer<LevitatedPlayer>().Start(lift, hang);
		});

		public void Start(float liftPx, int hangTicks) {
			if (t > 0)
				return;
			SpellNet.Send(nameof(LevitatedPlayer), w => {
				w.Write((byte)Player.whoAmI);
				w.Write(liftPx);
				w.Write(hangTicks);
			});
			using var synced = FxMirror.Pause();
			lift = liftPx;
			hang = hangTicks;
			t = 1;
			SoundEngine.PlaySound(SoundID.Item8 with { Pitch = 0.4f, Volume = 0.6f }, Player.Center);
		}

		public override void PreUpdateMovement() {
			if (t <= 0)
				return;
			if (Player.dead || Player.mount.Active) {
				t = 0;
				return;
			}
			if (t <= LevitatedNPC.LiftTicks)
				Player.velocity.Y = -2f * lift / LevitatedNPC.LiftTicks * (1f - t / (float)LevitatedNPC.LiftTicks);
			else
				Player.velocity.Y = 0.25f * System.MathF.Sin(t * 0.25f);
			Player.fallStart = (int)(Player.position.Y / 16f);
			if (Main.rand.NextBool(2)) {
				Core.Visuals.InkSparks.SpawnIn(new Vector2(Player.position.X, Player.Bottom.Y - 4f), Player.width, 4, new Vector2(0f, -1.5f), new Color(185, 140, 255), 0.9f, Core.Visuals.InkSparks.Motion.Float);
			}
			if (++t > LevitatedNPC.LiftTicks + hang)
				t = 0;
		}
	}
}
