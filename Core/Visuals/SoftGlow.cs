using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Soft round 64x64 glow generated in code. A stand-in for projectiles and wisps without art; independent of particles
	/// (which the graphics quality setting cuts).
	/// </summary>
	public static class SoftGlow
	{
		static Texture2D texture;

		public static Texture2D Texture {
			get {
				if (texture == null || texture.IsDisposed) {
					const int size = 64;
					var data = new Color[size * size];
					var c = new Vector2(size / 2f);
					for (int y = 0; y < size; y++)
						for (int x = 0; x < size; x++) {
							float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) / (size / 2f);
							float a = MathHelper.Clamp(1f - d, 0f, 1f);
							a *= a;
							data[y * size + x] = Color.White * a;
						}
					texture = new Texture2D(Main.graphics.GraphicsDevice, size, size);
					texture.SetData(data);
				}
				return texture;
			}
		}

		/// <summary>Draws the glow in world coordinates (additive: the colour's alpha is zeroed).</summary>
		public static void Draw(Vector2 world, Color color, float radius) {
			var c = color;
			c.A = 0;
			Main.EntitySpriteDraw(Texture, world - Main.screenPosition, null, c, 0f, new Vector2(32f), radius / 32f, SpriteEffects.None, 0f);
		}

		/// <summary>Squashed glow: radius <paramref name="radiusX"/> horizontally, <paramref name="radiusY"/> vertically (a glow flattened on the ground).</summary>
		public static void DrawFlat(Vector2 world, Color color, float radiusX, float radiusY) {
			var c = color;
			c.A = 0;
			Main.EntitySpriteDraw(Texture, world - Main.screenPosition, null, c, 0f, new Vector2(32f), new Vector2(radiusX, radiusY) / 32f, SpriteEffects.None, 0f);
		}

		internal static void Unload() {
			var t = texture;
			texture = null;
			if (t != null)
				Main.QueueMainThreadAction(t.Dispose);
		}
	}

	/// <summary>
	/// Soft 256x256 ring (shock wave) generated in code: a bright rim near the edge falling off softly inward and outward, a
	/// faint haze inside. Drawn additively like <see cref="SoftGlow"/>.
	/// </summary>
	public static class SoftRing
	{
		static Texture2D texture;

		const int Size = 256;

		public static Texture2D Texture {
			get {
				if (texture == null || texture.IsDisposed) {
					var data = new Color[Size * Size];
					var c = new Vector2(Size / 2f);
					for (int y = 0; y < Size; y++)
						for (int x = 0; x < Size; x++) {
							float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) / (Size / 2f);
							// the rim sits at 0.9 radius: sharper falloff outside, longer inside (the wave drags light behind it)
							float w = d < 0.9f ? 0.12f : 0.05f;
							float rim = System.MathF.Exp(-((d - 0.9f) * (d - 0.9f)) / (w * w));
							// the haze fades with the rim's outer falloff, with no step at 0.9 (a seam shows otherwise)
							float haze = 0.12f * System.MathF.Min(d, 0.9f) * (d < 0.9f ? 1f : rim);
							float a = MathHelper.Clamp(rim + haze, 0f, 1f);
							data[y * Size + x] = Color.White * a;
						}
					texture = new Texture2D(Main.graphics.GraphicsDevice, Size, Size);
					texture.SetData(data);
				}
				return texture;
			}
		}

		/// <summary>Ring whose rim has outer radius <paramref name="radius"/> (world pixels).</summary>
		public static void Draw(Vector2 world, Color color, float radius) {
			var c = color;
			c.A = 0;
			Main.EntitySpriteDraw(Texture, world - Main.screenPosition, null, c, 0f, new Vector2(Size / 2f), radius / (Size / 2f * 0.9f), SpriteEffects.None, 0f);
		}

		internal static void Unload() {
			var t = texture;
			texture = null;
			if (t != null)
				Main.QueueMainThreadAction(t.Dispose);
		}
	}

	internal class SoftGlowSystem : ModSystem
	{
		public override void Unload() {
			SoftGlow.Unload();
			SoftRing.Unload();
		}
	}
}
