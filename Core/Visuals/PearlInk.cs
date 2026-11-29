using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Tier-V pearl colour (book, slots, Rewind, Barrier, Swap): cycles pink, lilac, light blue, cream. <see cref="At"/> gives
	/// the colour for a phase (any number, period 1).
	/// </summary>
	public static class PearlInk
	{
		static readonly Color[] Stops = {
			new(255, 205, 235), new(205, 185, 255), new(185, 240, 255), new(255, 245, 220),
		};

		public static Color At(float phase) {
			phase -= (float)System.Math.Floor(phase);
			float f = phase * Stops.Length;
			int i = (int)f;
			return Color.Lerp(Stops[i % Stops.Length], Stops[(i + 1) % Stops.Length], f - i);
		}

		/// <summary>A phase that drifts with time (for shimmer).</summary>
		public static float Now(float speed = 0.01f) => (float)(Main.timeForVisualEffects * speed);

		/// <summary>
		/// Glint strip: a soft glow stretched along <paramref name="angle"/> from <paramref name="from"/> for
		/// <paramref name="length"/> px, <paramref name="width"/> px thick; additive (the colour's alpha is zeroed).
		/// </summary>
		public static void Streak(Vector2 from, float angle, float length, float width, Color color) {
			if (length <= 1f || width <= 0f)
				return;
			color.A = 0;
			var dir = angle.ToRotationVector2();
			Main.EntitySpriteDraw(SoftGlow.Texture, from + dir * length * 0.5f - Main.screenPosition, null, color, angle, new Vector2(32f),
				new Vector2(length / 64f, width / 64f), SpriteEffects.None, 0f);
		}
	}
}
