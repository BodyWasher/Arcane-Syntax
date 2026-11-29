using System.Collections.Generic;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Forms.GreatCursor
{
	/// <summary>
	/// Visual-only flash of a Great Cursor strike: white flash, star and spell-coloured sparks; bigger, brighter and
	/// higher-pitched with heat. ai[0] = heat, ai[1] = 24-bit RGB colour, ai[2] = Radius.
	/// </summary>
	public class CursorStrike : ModProjectile
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.FallingStar}";   // never drawn

		const int Life = 22;
		List<Mote> motes;

		int Heat => (int)Projectile.ai[0];
		float Power => 0.45f + 0.55f * Heat / (float)GreatCursorPlayer.MaxHeat;
		float Size => 26f * (1f + 0.6f * Projectile.ai[2]);

		Color Ink {
			get {
				int rgb = (int)Projectile.ai[1];
				return new Color((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
			}
		}

		public static void Spawn(SpellCast cast, Vector2 at, int heat, int radius) {
			if (cast.Caster.whoAmI != Main.myPlayer)
				return;
			var ink = cast.Spell.Ink;
			// ink pixels and sparks at the target, more with heat
			float k = 1f + heat / (float)GreatCursorPlayer.MaxHeat;
			InkPixels.Burst(at, (int)(22 * k * k), 4f + 3f * k, cast.Spell.Style, ink, life: 30);
			InkPixels.Burst(at, (int)(10 * k * k), 7f + 3f * k, cast.Spell.Style, ink, -Vector2.UnitY, 2.2f, 24, InkPixels.Kind.Spark);
			for (int i = 0; i < 6 + heat; i++)
				InkSparks.Spawn(at, Main.rand.NextVector2Circular(5f, 5f) * k, Main.rand.NextBool(3) ? Color.White : ink, Main.rand.NextFloat(0.9f, 1.4f),
					InkSparks.Motion.Burst);
			Projectile.NewProjectile(cast.Source, at, Vector2.Zero, ModContent.ProjectileType<CursorStrike>(), 0, 0f, cast.Caster.whoAmI,
				heat, (ink.R << 16) | (ink.G << 8) | ink.B, radius);
		}

		public override void SetDefaults() {
			Projectile.width = 8;
			Projectile.height = 8;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Life;
		}

		public override bool ShouldUpdatePosition() => false;

		struct Mote
		{
			public Vector2 Pos, Vel;
			public int Age, Life;
			public float Size;
			public Color Color;
		}

		public override void AI() {
			int age = Life - Projectile.timeLeft;
			if (age == 0 && !Main.dedServ) {
				motes = new List<Mote>();
				float p = Power;
				int count = 6 + Heat;
				for (int i = 0; i < count; i++) {
					float far = Main.rand.NextFloat();
					motes.Add(new Mote {
						Pos = Projectile.Center,
						Vel = Main.rand.NextVector2Unit() * MathHelper.Lerp(1.5f, 9f, far * far) * (0.7f + 0.5f * p),
						Life = Main.rand.Next(12, Life),
						Size = Main.rand.NextFloat(1.2f, 3f) * (0.8f + 0.4f * p),
						Color = Main.rand.NextBool(3) ? Color.White : Color.Lerp(Ink, Color.White, Main.rand.NextFloat(0.3f)),
					});
				}
				SoundEngine.PlaySound(SoundID.Item9 with { Pitch = -0.3f + 0.08f * Heat, Volume = 0.5f + 0.03f * Heat, MaxInstances = 4 }, Projectile.Center);
				if (Heat >= GreatCursorPlayer.MaxHeat - 2 && Projectile.owner == Main.myPlayer)
					ScreenFx.Shake(0.8f, 0.8f);
			}
			Lighting.AddLight(Projectile.Center, Ink.ToVector3() * Power * (1f - age / (float)Life));
			if (motes == null)
				return;
			for (int i = motes.Count - 1; i >= 0; i--) {
				var m = motes[i];
				if (++m.Age >= m.Life) {
					motes.RemoveAt(i);
					continue;
				}
				m.Vel *= 0.88f;
				m.Pos += m.Vel;
				motes[i] = m;
			}
		}

		public override bool PreDraw(ref Color lightColor) {
			int age = Life - Projectile.timeLeft;
			var c = Projectile.Center;
			var ink = Ink;
			float p = Power;
			float flash = System.Math.Max(0f, 1f - age / 7f);
			if (flash > 0f) {
				SoftGlow.Draw(c, ink * (0.7f * flash * p), Size * 1.6f);
				SoftGlow.Draw(c, Color.White * flash, Size * 0.6f * (0.7f + 0.3f * p));
				Strokes.Star(c, Size * 1.4f * flash * p, ink, flash);
			}
			if (motes != null)
				foreach (var m in motes) {
					float fade = 1f - m.Age / (float)m.Life;
					float speed = m.Vel.Length();
					if (speed > 1.5f)
						PearlInk.Streak(m.Pos - m.Vel, m.Vel.ToRotation(), speed * 1.8f + m.Size * 2f, m.Size * 1.3f, m.Color * (0.8f * fade));
					SoftGlow.Draw(m.Pos, Color.Lerp(m.Color, Color.White, 0.3f) * fade, m.Size * 1.3f);
				}
			return false;
		}
	}
}
