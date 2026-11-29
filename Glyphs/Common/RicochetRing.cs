using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Common
{
	/// <summary>
	/// Visual only for Ricochet: at the bounce point small stroke rings stand across the new direction, spread forward, widen and fade, with a short star in the center.
	/// ai[0] is the new direction angle, ai[1] the spell colour (24-bit RGB).
	/// </summary>
	public class RicochetRing : ModProjectile
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.FallingStar}";   // not drawn

		const int Life = 14;

		public override void SetDefaults() {
			Projectile.width = 8;
			Projectile.height = 8;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Life;
		}

		int Age => Life - Projectile.timeLeft;

		Color Ink {
			get {
				int rgb = (int)Projectile.ai[1];
				return new Color((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
			}
		}

		public override bool PreDraw(ref Color lightColor) {
			float u = Age / (float)Life;
			float angle = Projectile.ai[0];
			var dir = angle.ToRotationVector2();
			var ink = Ink;
			// three rings one after another along the direction, the farther later and smaller
			for (int i = 0; i < 3; i++) {
				float k = MathHelper.Clamp(u * 1.4f - i * 0.15f, 0f, 1f);
				if (k <= 0f || k >= 1f)
					continue;
				float e = 1f - (1f - k) * (1f - k);
				var c = Projectile.Center + dir * (6f + 26f * e + i * 8f);
				float rx = 7f + 9f * e - i * 1.5f;
				float a = (1f - k) * (1f - k);
				Strokes.Ellipse(c, rx * 1.06f, Strokes.Light(ink, 0.3f * a), 3.5f, 0.38f, Strokes.Half.All, 20, angle + MathHelper.PiOver2);
				Strokes.Ellipse(c, rx, Strokes.Light(Color.Lerp(Color.White, ink, k), 0.95f * a), 1.5f, 0.38f, Strokes.Half.All, 20, angle + MathHelper.PiOver2);
			}
			float flash = 1f - MathHelper.Clamp(u / 0.4f, 0f, 1f);
			if (flash > 0f)
				Strokes.Star(Projectile.Center, 20f * flash, ink, flash, angle);
			return false;
		}
	}
}
