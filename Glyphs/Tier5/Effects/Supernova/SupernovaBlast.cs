using System.Collections.Generic;
using System.IO;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Supernova
{
	/// <summary>Supernova blast in two acts: a charge (<see cref="Charge"/> ticks: sparks pulled into a point, the core grows and turns blue-white, the point follows a direct target)
	/// and a flash (damage on the owner only, shockwaves, star rays, sparks, nebula cloud, cooling core, screen shake). Drawn by hand (<see cref="SoftGlow"/>, <see cref="SoftRing"/>); dust is cut by the quality setting.</summary>
	public class SupernovaBlast : ModProjectile
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.FallingStar}";   // not drawn

		/// <summary>Charge before the flash, in ticks.</summary>
		public const int Charge = 14;

		/// <summary>Lifetime after the flash (waves, sparks, cloud).</summary>
		const int After = 52;

		static readonly Color Core = new(255, 255, 255);
		static readonly Color Cyan = new(140, 210, 255);
		static readonly Color Violet = new(165, 110, 255);
		static readonly Color Gold = new(255, 215, 140);

		struct Mote
		{
			public Vector2 Pos, Vel;
			public int Age, Life;
			public float Size;
			public Color Color;
			/// <summary>0 pulled in (charge), 1 flash spark (streak by speed), 2 cloud.</summary>
			public byte Kind;
		}

		SpellCast cast;
		SupernovaEffect effect;
		GlyphStats stats;
		NPC direct;
		List<Mote> motes;
		float[] rays;   // ray angles and lengths: pairs (angle, length fraction)

		float Radius => Projectile.ai[0];

		// picture scale: random per blast; damage uses the true radius
		float look = 1f;
		float spin;

		/// <summary>Picture radius: damage radius x a random scale of 0.8-1.25.</summary>
		float Visual => Radius * look;
		int Age => (int)Projectile.localAI[0];
		// ink pixels: the caster's spell color and material; other clients get Supernova violet
		InkStyle PixelStyle => cast?.Spell.Style ?? (InkStyle)sentStyle;
		Color PixelInk => cast?.Spell.Ink ?? (sentInk.A > 0 ? sentInk : Violet);

		byte sentStyle;
		Color sentInk;   // for the other clients (extra AI)

		public override void SendExtraAI(BinaryWriter writer) {
			writer.Write((byte)PixelStyle);
			writer.Write(PixelInk.PackedValue);
		}

		public override void ReceiveExtraAI(BinaryReader reader) {
			sentStyle = reader.ReadByte();
			sentInk = new Color { PackedValue = reader.ReadUInt32() };
		}

		public static void Spawn(SpellCast cast, SupernovaEffect effect, GlyphStats stats, Vector2 at, NPC direct) {
			int id = Projectile.NewProjectile(cast.Source, at, Vector2.Zero, ModContent.ProjectileType<SupernovaBlast>(), 0, 0f, cast.Caster.whoAmI,
				SupernovaEffect.RadiusFor(stats));
			if (Main.projectile[id].ModProjectile is SupernovaBlast blast) {
				blast.cast = cast;
				blast.effect = effect;
				blast.stats = stats;
				blast.direct = direct;
				global::ArcaneSyntax.Core.Net.SpellNet.SyncProjectile(blast.Projectile);
			}
		}

		public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1600;

		public override void SetDefaults() {
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Charge + After;
		}

		void Begin() {
			look = Main.rand.NextFloat(0.8f, 1.25f);
			spin = Main.rand.NextFloat(-0.35f, 0.35f);
			motes = new List<Mote>();
			Projectile.timeLeft = System.Math.Max(Projectile.timeLeft, SupernovaStar.Length + 2);   // the star may outlive the waves
			rays = new float[2 * 12];
			for (int i = 0; i < 12; i++) {
				rays[2 * i] = MathHelper.TwoPi * i / 12f + Main.rand.NextFloat(-0.2f, 0.2f);
				rays[2 * i + 1] = i % 2 == 0 ? Main.rand.NextFloat(0.95f, 1.35f) : Main.rand.NextFloat(0.45f, 0.75f);
			}
			SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -0.7f, Volume = 0.55f, MaxInstances = 4 }, Projectile.Center);
		}

		public override void AI() {
			if (motes == null)
				Begin();
			int age = Age;
			Projectile.localAI[0]++;

			if (age < Charge) {
				if (direct is { active: true })
					Projectile.Center = direct.Center;
				if (!Main.dedServ) {
					Implode(age);
					// ink pixels are pulled into the star and arrive at the flash
					if (age == 0)
						InkPixels.Gather(Projectile.Center, Visual * 0.8f, 70, Charge, PixelStyle, PixelInk);
				}
				Lighting.AddLight(Projectile.Center, 0.4f + age * 0.04f, 0.5f + age * 0.04f, 0.9f);
			}
			else if (age == Charge)
				Burst();
			else {
				float t = MathHelper.Clamp((age - Charge) / (float)After, 0f, 1f);
				Lighting.AddLight(Projectile.Center, Violet.ToVector3() * 2.2f * (1f - t));
			}

			for (int i = motes.Count - 1; i >= 0; i--) {
				var m = motes[i];
				m.Age++;
				if (m.Age >= m.Life) {
					motes.RemoveAt(i);
					continue;
				}
				if (m.Kind == 0) {
					// pulled in and accelerating toward the center
					var to = Projectile.Center - m.Pos;
					m.Vel = Vector2.Lerp(m.Vel, to * 0.2f, 0.25f);
				}
				else if (m.Kind == 1)
					m.Vel *= 0.9f;
				else if (m.Kind == 3)
					m.Vel *= 0.93f;
				else
					m.Vel *= 0.95f;
				m.Pos += m.Vel;
				motes[i] = m;
			}
		}

		/// <summary>Sparks from the edge of the radius fly inward, denser toward the end of the charge.</summary>
		void Implode(int age) {
			int count = 3 + age / 3;
			for (int i = 0; i < count; i++) {
				var dir = Main.rand.NextVector2Unit();
				motes.Add(new Mote {
					Pos = Projectile.Center + dir * Visual * Main.rand.NextFloat(0.6f, 1.05f),
					Vel = dir.RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-2f, 2f),
					Life = Charge - age + 2,
					Size = Main.rand.NextFloat(2f, 4f),
					Color = Main.rand.NextBool(3) ? Gold : Cyan,
					Kind = 0,
				});
			}
		}

		void Burst() {
			var at = Projectile.Center;
			SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.35f, Volume = 1f }, at);
			SoundEngine.PlaySound(SoundID.Item74 with { Pitch = -0.2f, Volume = 0.8f }, at);
			SoundEngine.PlaySound(SoundID.Item122 with { Pitch = 0.2f, Volume = 0.5f }, at);
			if (!Main.dedServ) {
				Main.instance.CameraModifiers.Add(new PunchCameraModifier(at, Main.rand.NextVector2Unit(), 7f, 9f, 22, 1600f, "ArcaneSyntax/Supernova"));
				Sparks(at);
				InkPixels.Burst(at, 260, 16f, PixelStyle, PixelInk, life: 44);
				InkPixels.Burst(at, 140, 22f, PixelStyle, PixelInk, life: 30, kind: InkPixels.Kind.Spark);
			}
			if (Projectile.owner != Main.myPlayer || cast == null)
				return;
			float radius = Radius;
			foreach (var npc in Main.ActiveNPCs) {
				if (!SpellCast.CanTarget(npc) || SpellCast.Reach(npc, at) > radius)
					continue;
				if (npc != direct && !cast.FirstSplash(effect, npc))
					continue;
				effect.BlastHit(npc == direct ? cast : cast.Edge(), npc, stats);   // the edge takes 70%
			}
		}

		/// <summary>Flash sparks (streaks with drag), nebula cloud and a pinch of vanilla dust.</summary>
		void Sparks(Vector2 at) {
			float r = Visual;
			int sparks = 150 + (int)(r / 2f);
			for (int i = 0; i < sparks; i++) {
				var dir = Main.rand.NextVector2Unit();
				float speed = Main.rand.NextFloat(0.25f, 1f);
				speed = speed * speed * r * 0.16f + 2f;   // many slow and a few very fast
				motes.Add(new Mote {
					Pos = at + dir * Main.rand.NextFloat(4f),
					Vel = dir * speed,
					Life = Main.rand.Next(22, 46),
					Size = Main.rand.NextFloat(1.6f, 3.4f),
					Color = Main.rand.Next(4) switch { 0 => Gold, 1 => Violet, _ => Cyan },
					Kind = 1,
				});
			}
			// stardust: twinkling points that fly farther than sparks and fade later
			for (int i = 0; i < 60; i++) {
				var dir = Main.rand.NextVector2Unit();
				motes.Add(new Mote {
					Pos = at + dir * Main.rand.NextFloat(r * 0.2f),
					Vel = dir * Main.rand.NextFloat(r * 0.03f, r * 0.11f),
					Life = Main.rand.Next(40, After + 10),
					Size = Main.rand.NextFloat(1.2f, 2.4f),
					Color = Main.rand.NextBool(3) ? Gold : Core,
					Kind = 3,
				});
			}
			for (int i = 0; i < 9; i++) {
				var dir = Main.rand.NextVector2Unit();
				motes.Add(new Mote {
					Pos = at + dir * Main.rand.NextFloat(r * 0.1f, r * 0.45f),
					Vel = dir * Main.rand.NextFloat(0.6f, 1.6f),
					Life = After - Main.rand.Next(6),
					Size = Main.rand.NextFloat(0.35f, 0.6f) * r,
					Color = Main.rand.NextBool() ? Violet : new Color(90, 120, 255),
					Kind = 2,
				});
			}
			for (int i = 0; i < 40; i++) {
				var d = Dust.NewDustPerfect(at, Main.rand.NextBool() ? DustID.Enchanted_Gold : DustID.PurpleTorch, Main.rand.NextVector2Circular(r / 8f, r / 8f), 0, default, 1.6f);
				d.noGravity = true;
			}
		}

		public override bool PreDraw(ref Color lightColor) {
			if (motes == null)
				return false;
			var at = Projectile.Center;
			float r = Visual;
			int age = Age;

			// clouds under everything else
			foreach (var m in motes)
				if (m.Kind == 2) {
					float t = m.Age / (float)m.Life;
					float fade = (t < 0.15f ? t / 0.15f : 1f - (t - 0.15f) / 0.85f) * 0.22f;
					SoftGlow.Draw(m.Pos, m.Color * fade, m.Size * (1f + 0.5f * t));
				}

			if (age < Charge) {
				float p = age / (float)Charge;
				SoftGlow.Draw(at, Violet * (0.25f * p), r * 0.55f * (1.2f - 0.6f * p));   // darkness haze contracts
				SoftGlow.Draw(at, Cyan * (0.5f + 0.5f * p), 10f + 26f * p * p);
				SoftGlow.Draw(at, Core * (0.6f + 0.4f * p), 4f + 12f * p * p);
			}
			else {
				int b = age - Charge;
				// flash: huge and instant
				if (b < 10) {
					float f = 1f - b / 10f;
					SoftGlow.Draw(at, Core * f, r * (0.7f + 0.6f * (1f - f)));
					SoftGlow.Draw(at, Cyan * (0.8f * f), r * 1.4f);
				}
				// shockwaves: wide violet and fast white in front
				float p1 = MathHelper.Clamp(b / 24f, 0f, 1f);
				float e1 = 1f - (1f - p1) * (1f - p1) * (1f - p1);
				if (p1 < 1f) {
					SoftRing.Draw(at, Violet * (System.MathF.Pow(1f - p1, 1.4f) * 0.9f), r * 1.1f * e1 + 6f);
					SoftRing.Draw(at, Cyan * (System.MathF.Pow(1f - p1, 1.8f) * 0.6f), r * 1.02f * e1 + 4f);
				}
				float p2 = MathHelper.Clamp((b - 2) / 14f, 0f, 1f);
				if (b >= 2 && p2 < 1f) {
					float e2 = 1f - (1f - p2) * (1f - p2);
					SoftRing.Draw(at, Core * ((1f - p2) * 0.85f), r * 1.2f * e2 + 4f);
				}
				// star rays: stretched glints that slowly rotate and fade
				float rayFade = 1f - MathHelper.Clamp(b / 30f, 0f, 1f);
				if (rayFade > 0f) {
					float grow = 1f - (1f - MathHelper.Clamp(b / 8f, 0f, 1f)) * (1f - MathHelper.Clamp(b / 8f, 0f, 1f));
					for (int i = 0; i < rays.Length; i += 2) {
						float angle = rays[i] + b * 0.004f;
						float len = r * rays[i + 1] * grow;
						Ray(at, angle, len, 7f + 6f * rayFade, Color.Lerp(Cyan, Core, 0.5f) * (rayFade * 0.75f));
						Ray(at, angle, len * 0.6f, 3f, Core * rayFade);
					}
				}
				// cooling core: white to blue to violet
				float cool = MathHelper.Clamp(b / (float)After, 0f, 1f);
				var coreColor = cool < 0.4f ? Color.Lerp(Core, Cyan, cool / 0.4f) : Color.Lerp(Cyan, Violet, (cool - 0.4f) / 0.6f);
				SoftGlow.Draw(at, coreColor * (1f - cool) * 0.9f, r * 0.3f * (1f - 0.5f * cool) + 8f);
				SoftGlow.Draw(at, Core * (1f - cool) * (1f - cool), 10f + r * 0.08f);
			}

			// sparks: pulled-in ones are points, flash ones are streaks by speed
			foreach (var m in motes) {
				if (m.Kind == 2)
					continue;
				float t = m.Age / (float)m.Life;
				float fade = m.Kind == 0 ? MathHelper.Clamp(m.Age / 3f, 0f, 1f) : 1f - t;
				if (m.Kind == 1) {
					float speed = m.Vel.Length();
					Ray(m.Pos - m.Vel, m.Vel.ToRotation(), speed * 2.5f + m.Size * 2f, m.Size * 2f, m.Color * (fade * 0.8f));
					SoftGlow.Draw(m.Pos, Color.Lerp(m.Color, Core, 0.6f) * fade, m.Size * 1.2f);
				}
				else if (m.Kind == 3) {
					float twinkle = 0.55f + 0.45f * System.MathF.Sin(m.Age * 0.6f + m.Pos.X * 0.05f);
					SoftGlow.Draw(m.Pos, m.Color * (fade * twinkle * 0.5f), m.Size * 3f);
					SoftGlow.Draw(m.Pos, Core * (fade * twinkle), m.Size);
				}
				else {
					SoftGlow.Draw(m.Pos, m.Color * (fade * 0.7f), m.Size * 2.5f);
					SoftGlow.Draw(m.Pos, Core * fade, m.Size);
				}
			}

			FourPointStar(at, age, r, spin);
			return false;
		}

		/// <summary>Four-ray star at the center, animated by <see cref="SupernovaStar"/> (tick <paramref name="t"/> since the blast began):
		/// long crosses with a white core, short pale diagonals, a core glow; drawn on top.</summary>
		static void FourPointStar(Vector2 at, float t, float r, float spin = 0f) {
			var p = SupernovaStar.At(t);
			if (p.Alpha <= 0.01f)
				return;
			float len = r * p.Len;
			float rot = MathHelper.ToRadians(p.Rot) + spin;
			for (int i = 0; i < 4; i++) {
				float a = rot + MathHelper.PiOver2 * i;
				Ray(at, a, len, p.Width, Cyan * (0.7f * p.Alpha));
				Ray(at, a, len * 0.85f, p.Width / 3f, Core * p.Alpha);
				Ray(at, a + MathHelper.PiOver4, len * p.Diag, p.Width * 0.5f, Color.Lerp(Cyan, Core, 0.4f) * (0.5f * p.Alpha));
			}
			if (p.Core > 0f)
				SoftGlow.Draw(at, Core * p.Alpha, p.Core);
		}

		/// <summary>Glint ray: a glow stretched along <paramref name="angle"/> from <paramref name="from"/>.</summary>
		static void Ray(Vector2 from, float angle, float length, float width, Color color) {
			if (length <= 1f)
				return;
			var c = color;
			c.A = 0;
			var tex = SoftGlow.Texture;
			var dir = angle.ToRotationVector2();
			Main.EntitySpriteDraw(tex, from + dir * length * 0.5f - Main.screenPosition, null, c, angle, new Vector2(32f),
				new Vector2(length / 64f, width / 64f), SpriteEffects.None, 0f);   // texture is 64 px: length and width as a whole
		}
	}
}
