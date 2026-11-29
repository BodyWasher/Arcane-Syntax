using System;
using Microsoft.Xna.Framework;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Easing curves of the animator tools: the same names and formulas as in the JS previews, so the game matches them.
	/// An unknown name falls back to sineInOut.
	/// </summary>
	public static class Easing
	{
		public static float Get(string name, float t) {
			t = MathHelper.Clamp(t, 0f, 1f);
			switch (name) {
				case "linear": return t;
				case "sineIn": return 1f - MathF.Cos(MathF.PI * t / 2f);
				case "sineOut": return MathF.Sin(MathF.PI * t / 2f);
				case "polyIn2": return t * t;
				case "polyIn3": return t * t * t;
				case "polyOut2": return 1f - (1f - t) * (1f - t);
				case "polyOut3": return 1f - (1f - t) * (1f - t) * (1f - t);
				case "polyInOut2": return t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);
				case "backOut": {
					const float p = 1.7f;
					float s = t - 1f;
					return 1f + (p + 1f) * s * s * s + p * s * s;
				}
				case "hold": return t >= 1f ? 1f : 0f;
				default: return 0.5f - 0.5f * MathF.Cos(MathF.PI * t);
			}
		}
	}
}
