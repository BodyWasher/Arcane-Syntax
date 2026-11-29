using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using ReLogic.Graphics;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArcaneSyntax.UI.Common
{
	/// <summary>
	/// Raster pixel font for the book: Press Start 2P 8x8 (SIL OFL, Assets/Fonts/PressStart2P_OFL.txt), atlas
	/// pressstart.png + metrics pressstart.json. Drawn in art pixels: inside the book it scales with it and stays even.
	/// An unknown character becomes "?". With the config option <see
	/// cref="Core.Visuals.VisualsConfig.VanillaBookFont"/> the same calls draw Terraria's font (MouseText) scaled to
	/// the book line; the layout (Height, LineHeight, widths via Measure) is the same, so wrapping and fitting work
	/// unchanged, and vanilla letters are narrower than 8x8, so nothing overflows.
	/// </summary>
	public static class PixelFont
	{
		readonly record struct G(int X, int Y, int W, int H, int Ox, int Oy, int Adv);

		static Dictionary<char, G> glyphs;
		static Asset<Texture2D> atlas;
		static int ascent = 8;

		public const int Height = 8;
		public const int LineHeight = 10;

		static bool Vanilla => Core.Visuals.VisualsConfig.UseVanillaFont;
		static DynamicSpriteFont VFont => FontAssets.MouseText.Value;

		/// <summary>
		/// Scale of Terraria's font in art pixels: capitals about 7 px (like the 8x8 letters). Terraria's font has an
		/// empty margin on top, so the line is drawn higher by <see cref="VanillaLift"/> of its line height.
		/// </summary>
		static float VScale => 12f / VFont.LineSpacing;
		const float VanillaLift = 0.16f;

		static Vector2 VPos(Vector2 pos, float scale) => new(pos.X, pos.Y - VFont.LineSpacing * VScale * scale * VanillaLift);

		static bool Ready() {
			if (glyphs != null)
				return true;
			var mod = ModContent.GetInstance<global::ArcaneSyntax.ArcaneSyntax>();
			using var doc = JsonDocument.Parse(mod.GetFileBytes("Assets/Fonts/pressstart.json"));
			var root = doc.RootElement;
			ascent = root.GetProperty("ascent").GetInt32();
			var map = new Dictionary<char, G>();
			foreach (var p in root.GetProperty("glyphs").EnumerateObject()) {
				if (p.Name.Length != 1)
					continue;
				var v = p.Value;
				int I(string k) => v.TryGetProperty(k, out var e) ? (int)e.GetDouble() : 0;
				map[p.Name[0]] = new G(I("x"), I("y"), I("w"), I("h"), I("ox"), I("oy"), I("adv"));
			}
			glyphs = map;
			atlas = ModContent.Request<Texture2D>("ArcaneSyntax/Assets/Fonts/pressstart", AssetRequestMode.ImmediateLoad);
			return true;
		}

		static G Get(char c) {
			if (glyphs.TryGetValue(c, out var g))
				return g;
			if (glyphs.TryGetValue(char.ToUpperInvariant(c), out g))
				return g;
			return glyphs.TryGetValue('?', out g) ? g : default;
		}

		public static int Measure(string s) {
			if (string.IsNullOrEmpty(s))
				return 0;
			if (Vanilla)
				return (int)System.MathF.Ceiling(VFont.MeasureString(s).X * VScale);
			if (!Ready())
				return 0;
			int w = 0;
			foreach (char c in s)
				w += Get(c).Adv;
			return w;
		}

		/// <summary>Draw a string; <paramref name="pos"/> is the top-left of the line in art pixels.</summary>
		public static void Draw(SpriteBatch sb, string s, Vector2 pos, Color color) {
			if (string.IsNullOrEmpty(s))
				return;
			if (Vanilla) {
				sb.DrawString(VFont, s, VPos(pos, 1f), color, 0f, Vector2.Zero, VScale, SpriteEffects.None, 0f);
				return;
			}
			if (!Ready())
				return;
			int x = (int)System.Math.Round(pos.X), y = (int)System.Math.Round(pos.Y);
			var tex = atlas.Value;
			foreach (char c in s) {
				var g = Get(c);
				if (g.W > 0)
					sb.Draw(tex, new Rectangle(x + g.Ox, y + ascent + g.Oy, g.W, g.H), new Rectangle(g.X, g.Y, g.W, g.H), color);
				x += g.Adv;
			}
		}

		/// <summary>
		/// A string shrunk by <paramref name="scale"/> (a long name, a button label). The font pixels then become
		/// fractional, on purpose: long text matters more than even pixels.
		/// </summary>
		public static void Draw(SpriteBatch sb, string s, Vector2 pos, Color color, float scale) {
			if (scale >= 0.999f) {
				Draw(sb, s, pos, color);
				return;
			}
			if (string.IsNullOrEmpty(s))
				return;
			if (Vanilla) {
				sb.DrawString(VFont, s, VPos(pos, scale), color, 0f, Vector2.Zero, VScale * scale, SpriteEffects.None, 0f);
				return;
			}
			if (!Ready())
				return;
			var tex = atlas.Value;
			float x = pos.X;
			foreach (char c in s) {
				var g = Get(c);
				if (g.W > 0)
					sb.Draw(tex, new Vector2(x + g.Ox * scale, pos.Y + (ascent + g.Oy) * scale), new Rectangle(g.X, g.Y, g.W, g.H),
						color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
				x += g.Adv * scale;
			}
		}

		internal static void Unload() {
			glyphs = null;
			atlas = null;
		}
	}
}
