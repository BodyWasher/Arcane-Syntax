using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Grey pixel art tinted to the spell colour (the Slash blade recipe, shared): the light half (brightness above ~0.5) goes
	/// to a colour layer (colour lerped 0.35 toward white), the dark half to its own darker tinted layer (x<see cref="DarkInk"/>;
	/// grey is lifted from <see cref="DarkFloor"/> so a black outline also keeps a tint), with a light halo of the light layer
	/// on top. Layers are built once per texture.
	/// </summary>
	public static class InkSprite
	{
		public const float DarkFloor = 0.25f, DarkInk = 0.6f;

		static readonly Dictionary<string, (Texture2D Dark, Texture2D Light)> layers = new();

		static (Texture2D Dark, Texture2D Light) Layers(string path) {
			if (layers.TryGetValue(path, out var l) && !l.Dark.IsDisposed)
				return l;
			var src = ModContent.Request<Texture2D>(path, AssetRequestMode.ImmediateLoad).Value;
			var data = new Color[src.Width * src.Height];
			src.GetData(data);
			var dark = new Color[data.Length];
			var light = new Color[data.Length];
			for (int i = 0; i < data.Length; i++) {
				var c = data[i];
				if (c.A == 0)
					continue;
				float lum = (c.R + c.G + c.B) / (3f * 255f);   // mod images load with straight alpha (RawImgReader)
				float t = MathHelper.Clamp((lum - 0.5f) / 0.4f, 0f, 1f);
				byte g = (byte)(lum * 255);
				byte v = (byte)((DarkFloor + (1f - DarkFloor) * lum) * 255);
				float a = c.A / 255f;   // half-transparent art pixels stay half-transparent
				dark[i] = new Color(v, v, v) * ((1f - t) * a);
				light[i] = new Color(g, g, g) * (t * a);
			}
			var d = new Texture2D(Main.graphics.GraphicsDevice, src.Width, src.Height);
			d.SetData(dark);
			var lt = new Texture2D(Main.graphics.GraphicsDevice, src.Width, src.Height);
			lt.SetData(light);
			layers[path] = (d, lt);
			return (d, lt);
		}

		/// <summary>Draws the texture <paramref name="path"/> (grey art) tinted to <paramref name="ink"/>, in world coordinates.</summary>
		public static void Draw(string path, Vector2 world, Color ink, float rotation, float scale, float alpha = 1f, float halo = 0.4f, Vector2? pivot = null,
			Rectangle? frame = null, SpriteEffects effects = SpriteEffects.None) {
			var (dark, light) = Layers(path);
			var pos = world - Main.screenPosition;
			var size = frame.HasValue ? frame.Value.Size() : dark.Size();
			var origin = pivot ?? size / 2f;   // the frame point placed at world (center by default)
			Main.EntitySpriteDraw(dark, pos, frame, new Color(ink.ToVector3() * DarkInk) * alpha, rotation, origin, scale, effects, 0f);
			Main.EntitySpriteDraw(light, pos, frame, Color.Lerp(ink, Color.White, 0.35f) * alpha, rotation, origin, scale, effects, 0f);
			if (halo <= 0f)
				return;
			var add = ink * (alpha * halo);
			add.A = 0;
			for (int i = 0; i < 4; i++)
				Main.EntitySpriteDraw(light, pos + (MathHelper.PiOver2 * i).ToRotationVector2() * scale, frame, add, rotation, origin, scale, effects, 0f);
		}

		internal static void Unload() {
			var all = new List<(Texture2D, Texture2D)>(layers.Values);
			layers.Clear();
			Main.QueueMainThreadAction(() => {
				foreach (var (d, l) in all) {
					d?.Dispose();
					l?.Dispose();
				}
			});
		}
	}

	internal class InkSpriteSystem : ModSystem
	{
		public override void Unload() => InkSprite.Unload();
	}
}
