using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Sentence
{
	/// <summary>The Sentence blade: assembles from pixels above the player while aiming at the target, trembles, then flies in fast leaving sound-barrier rings; the hit deals damage (owner only) and shatters the blade into pixels.
	/// Drawn by hand with the ribbon shader <c>Assets/FX/Shaders/SentenceBlade.fx</c> through <see cref="PixelLayer"/>; the impact uses ordinary drawing (thin strokes would be eaten by the layer). Damage bypasses defense, since the stored damage already passed it.</summary>
	public class SentenceBlade : ModProjectile, IPixelated
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.FallingStar}";   // not drawn

		const int Assemble = 16;   // assembly from pixels at the player; the blade aims at the target
		const int Tremble = 30;    // tremble before launch, growing
		const int Launch = Assemble + Tremble;   // launch tick
		const int Fly = 8;         // flight to the target
		const int Fall = Launch + Fly;   // impact tick
		const int Stay = 20;
		const int BoomEvery = 2, BoomLife = 10;
		const int BladeFade = 8;     // the blade fades fast after impact
		const int WaveTicks = 12;    // impact waves fade sooner
		const float Length = 110f;
		const float BladeFrom = 0.26f;
		const float Sink = 14f;   // how far it sinks into the target after impact
		static readonly Color Crimson = new(255, 70, 50), Gold = new(255, 210, 130);

		static Asset<Effect> shader;
		static readonly VertexPositionColorTexture[] strip = new VertexPositionColorTexture[128];

		SpellCast cast;
		int damage;
		Vector2[] trail;   // past tip positions (afterimages); allocated in AI
		System.Collections.Generic.List<(Vector2 At, int Age)> booms;   // sound-barrier rings; allocated in AI
		Vector2 start;     // launch origin
		Vector2 dir = Vector2.UnitX;   // tip direction

		NPC Target => Main.npc[(int)Projectile.ai[0]];
		int Age => (int)Projectile.localAI[0];

		public static void Drop(SpellCast cast, NPC npc, int damage) {
			int id = Projectile.NewProjectile(cast.Source, cast.Caster.Center, Vector2.Zero, ModContent.ProjectileType<SentenceBlade>(),
				0, 0f, cast.Caster.whoAmI, npc.whoAmI, npc.Center.X, npc.Center.Y);
			if (Main.projectile[id].ModProjectile is SentenceBlade blade) {
				blade.cast = cast;
				blade.damage = damage;
			}
			SoundEngine.PlaySound(SoundID.Item71 with { Pitch = -0.5f, Volume = 0.35f }, npc.Center);
		}

		public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 900;

		public override void SetDefaults() {
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Fall + Stay;
		}

		/// <summary>Where it strikes: the target while alive (followed), else its last position.</summary>
		Vector2 Aim {
			get {
				var t = Target;
				if (t.active) {
					Projectile.ai[1] = t.Center.X;
					Projectile.ai[2] = t.Center.Y;
				}
				return new Vector2(Projectile.ai[1], Projectile.ai[2]);
			}
		}

		public override void AI() {
			trail ??= new Vector2[5];
			booms ??= new System.Collections.Generic.List<(Vector2, int)>();
			int age = Age;
			Projectile.localAI[0]++;
			var aim = Aim;
			for (int i = trail.Length - 1; i > 0; i--)
				trail[i] = trail[i - 1];
			trail[0] = Projectile.Center;
			for (int i = booms.Count - 1; i >= 0; i--) {
				var bm = booms[i];
				if (++bm.Age >= BoomLife)
					booms.RemoveAt(i);
				else
					booms[i] = bm;
			}
			if (age < Launch) {
				// above the player: the blade midpoint is over the head, the blade rotates around it
				var owner = Main.player[Projectile.owner];
				var anchor = owner.Center + new Vector2(0f, -54f);
				int side = aim.X >= owner.Center.X ? 1 : -1;
				var toTarget = (aim - anchor).SafeNormalize(new Vector2(side, 0f));
				float shake = 0f;
				if (age < Assemble) {
					// assembly: turns from horizontal toward the target;
					// pixels gather along the current blade line
					float k = age / (float)Assemble;
					float from = side > 0 ? 0f : MathHelper.Pi;
					float to = toTarget.ToRotation();
					dir = (from + MathHelper.WrapAngle(to - from) * (k * k * (3f - 2f * k))).ToRotationVector2();
					if (age % 4 == 0 && age < Assemble - 4 && !Main.dedServ)
						for (int j = 0; j < 8; j++) {
							var at = anchor + dir * Length * ((j + 0.5f) / 8f - 0.5f);
							InkPixels.Gather(at, 46f, 5, Assemble - age, InkStyle.Blood, Crimson);
							InkPixels.Gather(at, 30f, 2, Assemble - age, InkStyle.Holy, Gold, InkPixels.Kind.Spark);
						}
				}
				else {
					// tremble before launch, growing; the blade keeps aiming
					float k = (age - Assemble) / (float)Tremble;
					dir = toTarget.RotatedBy(Main.rand.NextFloat(-1f, 1f) * 0.08f * k);
					shake = 0.5f + 4.5f * k * k;
					if (Main.rand.NextFloat() < k)
						InkSparks.Spawn(anchor + dir * Length * Main.rand.NextFloat(-0.5f, 0.5f), Main.rand.NextVector2Circular(1.5f, 1.5f), Main.rand.NextBool() ? Crimson : Gold,
							0.8f, InkSparks.Motion.Burst);
				}
				Projectile.Center = anchor + dir * Length * 0.5f + Main.rand.NextVector2Circular(shake, shake);
				start = Projectile.Center;
				Lighting.AddLight(Projectile.Center, 0.6f, 0.25f, 0.15f);
			}
			else if (age < Fall) {
				// flies in with acceleration; sound-barrier rings stay behind
				if (age == Launch)
					SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.3f, Volume = 0.5f }, Projectile.Center);
				float u = (age - Launch + 1) / (float)Fly;
				dir = (aim - start).SafeNormalize(dir);
				Projectile.Center = Vector2.Lerp(start, aim, u * u);
				if ((age - Launch) % BoomEvery == 1)
					booms.Add((Projectile.Center - dir * Length * 0.35f, 0));
				Lighting.AddLight(Projectile.Center, 1f, 0.45f, 0.3f);
			}
			else {
				Projectile.Center = aim + dir * Sink * System.Math.Min(1f, (age - Fall + 1) / 3f);
				if (age == Fall)
					Impact(aim);
				Lighting.AddLight(aim, 0.8f * (1f - (age - Fall) / (float)Stay), 0.3f, 0.2f);
			}
		}

		void Impact(Vector2 at) {
			SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.4f, Volume = 0.4f }, at);
			SoundEngine.PlaySound(SoundID.Item37 with { Pitch = -0.3f, Volume = 0.35f }, at);
			if (!Main.dedServ) {
				Main.instance.CameraModifiers.Add(new PunchCameraModifier(at, dir, 6f, 8f, 14, 1200f, "ArcaneSyntax/Sentence"));
				ScreenFx.Shake(3f);
				// the blade bursts into pixels along its length; a flash of sparks, small ones drift up and away
				for (int k = 0; k < 6; k++) {
					var p = at - dir * Length * (k + 0.5f) / 6f;
					InkPixels.Burst(p, 22, 7f, InkStyle.Blood, Crimson, life: 36);
					InkPixels.Burst(p, 8, 6f, InkStyle.Holy, Gold, life: 30, kind: InkPixels.Kind.Spark);
				}
				for (int i = 0; i < 30; i++)
					InkSparks.Spawn(at - dir * Length * Main.rand.NextFloat(), Main.rand.NextVector2Circular(7f, 7f), Main.rand.NextBool() ? Crimson : Gold,
						Main.rand.NextFloat(1.1f, 1.5f), InkSparks.Motion.Burst);
				for (int i = 0; i < 16; i++)
					InkSparks.Spawn(at - dir * Length * Main.rand.NextFloat(), new Vector2(Main.rand.NextFloat(-1f, 1f), -Main.rand.NextFloat(0.3f, 1.2f)),
						Color.Lerp(Gold, Color.White, 0.3f), Main.rand.NextFloat(0.6f, 0.9f), InkSparks.Motion.Rise);
			}
			var t = Target;
			if (t.active)
				SentencedNPC.Burst(t);   // the lights around the target burst with the impact
			if (Projectile.owner == Main.myPlayer && cast != null && t.active && SpellCast.CanTarget(t))
				cast.Strike(t, damage, 6f, dir.X >= 0f ? 1 : -1, armorPenetration: t.defense * 2 + 2);
		}

		// ---------------- drawing

		/// <summary>Half-width of the blade along its length (u: 0 pommel .. 1 tip), in px.</summary>
		static float HalfWidth(float u) {
			const float Knob = 0.08f, GripEnd = 0.24f;
			if (u < Knob)
				return System.Math.Max(3.6f * System.MathF.Sqrt(System.MathF.Sin(MathHelper.Pi * u / Knob)), u > Knob * 0.5f ? 2.2f : 0f);
			if (u < GripEnd)
				return 2.2f;
			if (u < BladeFrom)
				return MathHelper.Lerp(2.2f, 5.5f, (u - GripEnd) / (BladeFrom - GripEnd));
			float t = (u - BladeFrom) / (1f - BladeFrom);
			return 5.5f * System.MathF.Pow(1f - t, 0.75f) * (1f - 0.12f * System.MathF.Sin(t * MathHelper.Pi));   // slightly leaf-shaped
		}

		static Matrix Transform => Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y, 0f) * Main.GameViewMatrix.TransformationMatrix
			* Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, -1, 1);

		/// <summary>Blade ribbon from <paramref name="pommel"/> down along <paramref name="dir"/>; ribbon width is twice the blade width x <paramref name="widen"/>.</summary>
		static int BuildBlade(Vector2 pommel, Vector2 dir, float widen, Color c) {
			const int N = 56;
			var n = dir.RotatedBy(MathHelper.PiOver2);
			for (int i = 0; i <= N; i++) {
				float u = i / (float)N;
				var p = pommel + dir * Length * u;
				float w = HalfWidth(u) * 2f * widen;
				strip[2 * i] = new VertexPositionColorTexture(new Vector3(p + n * w, 0f), c, new Vector2(u, 0f));
				strip[2 * i + 1] = new VertexPositionColorTexture(new Vector3(p - n * w, 0f), c, new Vector2(u, 1f));
			}
			return N + 1;
		}

		static void Draw(Effect fx, string technique, int pairs, float alpha, float len, float ghost, float speed, float fuller) {
			fx.CurrentTechnique = fx.Techniques[technique];
			fx.Parameters["uTransform"]?.SetValue(Transform);
			fx.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
			fx.Parameters["uAlpha"]?.SetValue(alpha);
			fx.Parameters["uLen"]?.SetValue(len);
			fx.Parameters["uGhost"]?.SetValue(ghost);
			fx.Parameters["uSpeed"]?.SetValue(speed);
			fx.Parameters["uFuller"]?.SetValue(fuller);
			var gd = Main.graphics.GraphicsDevice;
			gd.BlendState = BlendState.AlphaBlend;   // the shader outputs premultiplied color: the body covers, flame and glow add
			gd.RasterizerState = RasterizerState.CullNone;
			gd.DepthStencilState = DepthStencilState.None;
			foreach (var pass in fx.CurrentTechnique.Passes) {
				pass.Apply();
				gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, strip, 0, pairs * 2 - 2);
			}
		}

		/// <summary>Visibility: fades in over the second half of assembly, full in flight, fades over <see cref="BladeFade"/> ticks after impact.</summary>
		float BladeAlpha => Age < Assemble ? MathHelper.Clamp((Age - Assemble * 0.4f) / (Assemble * 0.6f), 0f, 1f)
			: Age < Fall ? 1f : 1f - MathHelper.Clamp((Age - Fall) / (float)BladeFade, 0f, 1f);

		public bool UsePixelLayer => BladeAlpha > 0f;

		/// <summary>Blade, glow, afterimages and trail through the pixel layer (true pixel art at game scale).</summary>
		public void DrawPixelated() => DrawBlade();

		void DrawBlade() {
			float fade = BladeAlpha;
			if (fade <= 0f || Main.dedServ)
				return;
			int age = Age;
			bool flying = age >= Launch && age < Fall;
			float speed = age < Fall ? 1f : 0.25f;
			var down = dir;
			var tip = Projectile.Center;
			var pommel = tip - down * Length;
			// flight trail: a soft column behind the tip (wider than 6 px so the layer keeps it)
			if (flying) {
				Strokes.Beam(pommel - down * 140f, tip, Strokes.Light(Crimson, 0.45f), 24f, 130f, 16f);
				Strokes.Beam(pommel - down * 70f, tip - down * 20f, Strokes.Light(Gold, 0.5f), 8f, 80f, 16f);
			}
			shader ??= ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/SentenceBlade", AssetRequestMode.ImmediateLoad);
			var fx = shader.Value;
			var sb = Main.spriteBatch;
			sb.End();
			int pairs = BuildBlade(pommel, down, 1.35f, Color.White);
			Draw(fx, "Bloom", pairs, fade, Length, 0f, speed, 2f);
			if (flying && trail != null)
				for (int i = trail.Length - 1; i >= 1; i--) {
					if (trail[i] == Vector2.Zero)
						continue;
					pairs = BuildBlade(trail[i] - down * Length, down, 1f, Color.White);
					Draw(fx, "Blade", pairs, 0.55f * (1f - i / (float)trail.Length), Length, 1f, 1f, BladeFrom);
				}
			pairs = BuildBlade(pommel, down, 1f, Color.White);
			Draw(fx, "Blade", pairs, fade, Length, 0f, speed, BladeFrom);
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			if (flying)
				SoftGlow.Draw(tip, Color.White * 0.8f, 10f);
		}

		public override bool PreDraw(ref Color lightColor) {
			// the blade goes into the pixel layer; draw here if there is no layer this frame
			if (!PixelLayer.Active)
				DrawBlade();
			int age = Age;
			// sound barrier: rings across the flight stay behind, spread and fade; fresh ones are white
			if (booms != null)
				foreach (var bm in booms) {
					float p = bm.Age / (float)BoomLife;
					float e = 1f - (1f - p) * (1f - p);
					float rx = 26f * (0.8f + 1.1f * e);
					float rot = dir.ToRotation() + MathHelper.PiOver2;
					Strokes.Ellipse(bm.At, rx * 1.05f, Strokes.Light(Crimson, 0.25f * (1f - p)), 6f, 0.3f, rotation: rot);
					Strokes.Ellipse(bm.At, rx, Strokes.Light(Color.Lerp(Color.White, Gold, p), 0.85f * (1f - p) * (1f - p)), 1f + 2.5f * (1f - p), 0.3f, rotation: rot);
				}
			if (age < Fall)
				return false;
			// impact (ordinary drawing, thin strokes would be eaten by the layer): flash and star, light column, two stroke waves
			var aim = new Vector2(Projectile.ai[1], Projectile.ai[2]);
			int b = age - Fall;
			float flash = 1f - MathHelper.Clamp(b / 7f, 0f, 1f);
			if (flash > 0f) {
				SoftGlow.Draw(aim, Color.White * (0.75f * flash), 60f * (0.6f + 0.4f * flash));
				SoftGlow.Draw(aim, Strokes.Light(Crimson, 0.6f * flash), 100f);
				Strokes.Star(aim, 90f * flash, Crimson, flash);
				Strokes.Star(aim, 56f * flash, Gold, 0.7f * flash, MathHelper.PiOver4);
			}
			float pillar = MathHelper.Clamp(b / 3f, 0f, 1f) * (1f - MathHelper.Clamp((b - 3f) / 9f, 0f, 1f));
			if (pillar > 0f) {
				float h = 180f * (0.4f + 0.6f * MathHelper.Clamp(b / 6f, 0f, 1f));
				Strokes.Beam(aim - dir * h, aim, Strokes.Light(Crimson, 0.5f * pillar), 40f, h * 0.75f, 12f);
				Strokes.Beam(aim - dir * h * 0.7f, aim, Strokes.Light(Gold, 0.65f * pillar), 12f, h * 0.5f, 10f);
				Strokes.Beam(aim - dir * h * 0.5f, aim, Strokes.Light(Color.White, 0.8f * pillar), 4f, h * 0.4f, 8f);
			}
			float e1 = MathHelper.Clamp(b / (float)WaveTicks, 0f, 1f);
			if (e1 < 1f) {
				float w1 = 1f - (1f - e1) * (1f - e1) * (1f - e1);
				Strokes.Ellipse(aim, 20f + 120f * w1, Strokes.Light(Color.Lerp(Color.White, Gold, w1), (1f - e1) * (1f - e1)), 1f + 3f * (1f - e1), 0.3f);
			}
			float e2 = MathHelper.Clamp(b / (WaveTicks * 0.7f), 0f, 1f);
			if (e2 < 1f)
				Strokes.Ellipse(aim, 14f + 70f * (1f - (1f - e2) * (1f - e2)), Strokes.Light(Crimson, 0.75f * (1f - e2) * (1f - e2)), 1.5f + 3f * (1f - e2), 0.3f);
			return false;
		}

		public override void Unload() => shader = null;
	}
}
