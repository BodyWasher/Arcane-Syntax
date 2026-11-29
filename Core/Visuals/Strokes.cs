using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Crisp strokes instead of blurred textures: <see cref="Line"/> (a segment), <see cref="Ellipse"/> (an elliptical ring of
	/// segments, whole, far or near half) and <see cref="Beam"/> (a soft column: falls to zero across, fades smoothly at the
	/// ends, no "box"). All in world coordinates; a colour with A = 0 is light (additive under AlphaBlend).
	/// </summary>
	public static class Strokes
	{
		static Texture2D pixel;

		/// <summary>White 1x1 pixel (for shader quads and strokes).</summary>
		public static Texture2D Pixel {
			get {
				if (pixel == null || pixel.IsDisposed) {
					pixel = new Texture2D(Main.graphics.GraphicsDevice, 1, 1);
					pixel.SetData(new[] { Color.White });
				}
				return pixel;
			}
		}

		public static Color Light(Color c, float a) => new Color(c.R, c.G, c.B, 0) * a;

		public static void Line(Vector2 a, Vector2 b, Color c, float thickness) {
			var d = b - a;
			float len = d.Length();
			if (len < 0.5f || thickness <= 0f)
				return;
			Main.EntitySpriteDraw(Pixel, a - Main.screenPosition, null, c, (float)System.Math.Atan2(d.Y, d.X), new Vector2(0f, 0.5f),
				new Vector2(len, thickness), SpriteEffects.None, 0f);
		}

		/// <summary>Which part of an ellipse: whole, far (upper, behind the creature) or near (lower, in front of it).</summary>
		public enum Half { All, Back, Front }

		/// <summary>Ellipse of <paramref name="segments"/> segments; <paramref name="squash"/> is height to width (0.26 lies on the ground).</summary>
		public static void Ellipse(Vector2 c, float rx, Color col, float thick, float squash = 0.26f, Half half = Half.All, int segments = 36, float rotation = 0f) {
			if (rx < 1f)
				return;
			float from = half == Half.Front ? 0f : half == Half.Back ? MathHelper.Pi : 0f;
			float span = half == Half.All ? MathHelper.TwoPi : MathHelper.Pi;
			int n = half == Half.All ? segments : segments / 2;
			var prev = c + new Vector2(System.MathF.Cos(from) * rx, System.MathF.Sin(from) * rx * squash).RotatedBy(rotation);
			for (int k = 1; k <= n; k++) {
				float a = from + span * k / n;
				var p = c + new Vector2(System.MathF.Cos(a) * rx, System.MathF.Sin(a) * rx * squash).RotatedBy(rotation);
				Line(prev, p, col, thick);
				prev = p;
			}
		}

		/// <summary>
		/// Soft column from <paramref name="a"/> to <paramref name="b"/>: glow falls to zero across; along it, it fades in at a and
		/// out at b over the given lengths (at least the half width, so the ends are never cut into a box). Drawn in slices.
		/// </summary>
		public static void Beam(Vector2 a, Vector2 b, Color c, float width, float fadeA, float fadeB) {
			var g = SoftGlow.Texture;
			var d = b - a;
			float len = d.Length();
			if (len < 1f || width < 0.5f)
				return;
			const int Segs = 16;
			fadeA = MathHelper.Clamp(System.Math.Max(fadeA, width * 0.5f), 0f, len);
			fadeB = MathHelper.Clamp(System.Math.Max(fadeB, width * 0.5f), 0f, len);
			float rot = (float)System.Math.Atan2(d.Y, d.X), step = len / Segs;
			var src = new Rectangle(g.Width / 2, 0, 1, g.Height);
			var dir = d / len;
			for (int i = 0; i < Segs; i++) {
				float s = (i + 0.5f) * step;
				float k = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(s / fadeA, 0f, 1f)) * MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((len - s) / fadeB, 0f, 1f));
				if (k <= 0.002f)
					continue;
				Main.EntitySpriteDraw(g, a + dir * (i * step) - Main.screenPosition, src, c * k, rot, new Vector2(0f, g.Height / 2f),
					new Vector2(step, width / g.Height), SpriteEffects.None, 0f);
			}
		}

		static Texture2D gradient;

		/// <summary>Horizontal 64x1 gradient: full at the left edge, falling to zero at the right (quadratic).</summary>
		public static Texture2D Gradient {
			get {
				if (gradient == null || gradient.IsDisposed) {
					var data = new Color[64];
					for (int i = 0; i < 64; i++) {
						float t = 1f - i / 63f;
						data[i] = Color.White * (t * t);
					}
					gradient = new Texture2D(Main.graphics.GraphicsDevice, 64, 1);
					gradient.SetData(data);
				}
				return gradient;
			}
		}

		/// <summary>
		/// Light from a vertical edge outward: from the line x = <paramref name="edgeX"/> (between <paramref name="top"/> and
		/// <paramref name="bottom"/>) toward <paramref name="dir"/> (+-1) for <paramref name="reach"/> px, falling off quadratically;
		/// along the edge it fades in and out over <paramref name="fadeTop"/> / <paramref name="fadeBottom"/> px. In slices.
		/// A colour with A = 0 is light; a normal colour is shadow (darkening).
		/// </summary>
		public static void Side(float edgeX, float top, float bottom, int dir, float reach, Color c, float fadeTop, float fadeBottom) {
			float len = bottom - top;
			if (len < 1f || reach < 1f)
				return;
			const int Segs = 16;
			var tex = Gradient;
			float step = len / Segs;
			var fx = dir < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			var origin = dir < 0 ? new Vector2(64f, 0f) : Vector2.Zero;
			for (int i = 0; i < Segs; i++) {
				float s = (i + 0.5f) * step;
				float k = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(s / System.Math.Max(fadeTop, 1f), 0f, 1f))
					* MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((len - s) / System.Math.Max(fadeBottom, 1f), 0f, 1f));
				if (k <= 0.002f)
					continue;
				Main.EntitySpriteDraw(tex, new Vector2(edgeX, top + i * step) - Main.screenPosition, null, c * k, 0f, origin,
					new Vector2(reach / 64f, step), fx, 0f);   // exactly step: a +1 overlaps, and with light that shows as bright bands at every slice
			}
		}

		/// <summary>Four-ray star: a halo, two thin crossed rays, a white core.</summary>
		public static void Star(Vector2 at, float size, Color color, float alpha, float rot = 0f) {
			if (alpha <= 0f || size <= 0.5f)
				return;
			SoftGlow.Draw(at, color * (0.45f * alpha), size * 0.55f);
			var core = Color.Lerp(color, Color.White, 0.75f);
			for (int i = 0; i < 2; i++) {
				float a = rot + i * MathHelper.PiOver2;
				var dir = a.ToRotationVector2();
				PearlInk.Streak(at - dir * size * 1.1f, a, size * 2.2f, size * 0.09f, core * (0.9f * alpha));
			}
			SoftGlow.Draw(at, Color.White * alpha, size * 0.14f);
		}

		internal static void Unload() {
			var t = pixel;
			var g = gradient;
			pixel = null;
			gradient = null;
			Main.QueueMainThreadAction(() => {
				t?.Dispose();
				g?.Dispose();
			});
		}
	}

	internal class StrokesSystem : ModSystem
	{
		public override void Unload() => Strokes.Unload();
	}
}
