using System;
using System.Collections.Generic;
using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using ReLogic.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArcaneSyntax.UI.Common
{
	/// <summary>
	/// Palette and drawing of the book UI: leather, papyrus, ink. Everything is drawn by code; art textures replace
	/// parts while the layout stays.
	/// </summary>
	public static class BookStyle
	{
		// Leather
		public static readonly Color LeatherDark = new(44, 25, 16);
		public static readonly Color Leather = new(92, 54, 32);
		public static readonly Color LeatherLight = new(124, 78, 46);
		public static readonly Color Stitch = new(200, 160, 100);
		public static readonly Color Gold = new(204, 160, 74);

		// Papyrus
		public static readonly Color Paper = new(236, 220, 178);
		public static readonly Color PaperShade = new(218, 196, 146);
		public static readonly Color PaperEdge = new(176, 146, 96);

		// Ink
		public static readonly Color Ink = new(58, 36, 20);
		public static readonly Color InkFaint = new(120, 92, 62);
		public static readonly Color InkRed = new(150, 42, 28);

		/// <summary>
		/// Leather of tabs and sliders in the colour of the tier's book: dark (outline), main (current), light (hover),
		/// normal.
		/// </summary>
		public readonly record struct TabLeather(Color Dark, Color Main, Color Light, Color Idle);

		/// <summary>
		/// Computed by the same rule as the spreads (tools/bake_tier_items.py: hue of the tier book's cover, saturation
		/// and brightness in proportion, spectral muted) from the Novice brown colours.
		/// </summary>
		public static TabLeather TabLeatherFor(int tier) => tier switch {
			2 => new(new(20, 32, 49), new(41, 66, 103), new(58, 91, 139), new(87, 120, 168)),
			3 => new(new(38, 18, 48), new(80, 35, 101), new(109, 50, 137), new(137, 79, 165)),
			4 => new(new(35, 60, 60), new(71, 126, 126), new(99, 170, 170), new(84, 148, 148)),
			>= 5 => new(new(66, 56, 100), new(122, 108, 170), new(166, 156, 214), new(140, 130, 190)),   // tier V pearl: lilac leather; the normal colour is darker than the light one, else the paper-coloured "?" disappears
			_ => new(LeatherDark, Leather, LeatherLight, new(150, 110, 72)),
		};

		/// <summary>Frame colour by glyph kind: forms blue ink, effects vermilion, augments green.</summary>
		public static Color KindColor(GlyphKind kind) => kind switch {
			GlyphKind.Form => new Color(46, 86, 140),
			GlyphKind.Effect => new Color(150, 50, 36),
			_ => new Color(72, 108, 44),
		};

		static Texture2D Pixel => TextureAssets.MagicPixel.Value;
		static DynamicSpriteFont Font => FontAssets.MouseText.Value;

		public static void Rect(SpriteBatch sb, Rectangle r, Color c) => sb.Draw(Pixel, r, c);

		public static void Border(SpriteBatch sb, Rectangle r, Color c, int t = 1) {
			Rect(sb, new Rectangle(r.X, r.Y, r.Width, t), c);
			Rect(sb, new Rectangle(r.X, r.Bottom - t, r.Width, t), c);
			Rect(sb, new Rectangle(r.X, r.Y, t, r.Height), c);
			Rect(sb, new Rectangle(r.Right - t, r.Y, t, r.Height), c);
		}

		// --- Text --- Inside the book the text uses the pixel font (PixelFont, 8x8) directly in art pixels: it scales
		// with the book and stays even. Outside the book (wheel, tooltips) it is Terraria's normal font.

		static bool bookText;

		/// <summary>Start of the book pass: Text/Measure then use the pixel font in art pixels.</summary>
		public static void BeginBookText() => bookText = true;

		/// <summary>End of the book pass: Terraria's normal font again.</summary>
		public static void EndBookText() => bookText = false;

		/// <summary>Text size in current coordinate units (in the book: art pixels, the scale is ignored).</summary>
		public static Vector2 Measure(string s, float scale = 1f) =>
			bookText ? new Vector2(PixelFont.Measure(s), PixelFont.Height) : Font.MeasureString(s) * scale;

		public static float LineHeight(float scale = 1f) => bookText ? PixelFont.LineHeight : Font.LineSpacing * scale;

		public static void Text(SpriteBatch sb, string s, Vector2 pos, Color c, float scale = 1f, bool center = false) {
			if (string.IsNullOrEmpty(s))
				return;
			if (bookText) {
				if (center)
					pos.X -= PixelFont.Measure(s) / 2f;
				PixelFont.Draw(sb, s, pos, c);
				return;
			}
			var origin = center ? new Vector2(Font.MeasureString(s).X / 2f, 0f) : Vector2.Zero;
			sb.DrawString(Font, s, pos, c, 0f, origin, scale, SpriteEffects.None, 0f);
		}

		static readonly string[] RomanI = { "###", ".#.", ".#.", ".#.", ".#.", ".#.", "###" };
		static readonly string[] RomanV = { "#...#", "#...#", "#...#", ".#.#.", ".#.#.", "..#..", "..#.." };

		/// <summary>A Roman numeral drawn with pixels, 7 high (I is 3 wide, V is 5), centred in the rectangle.</summary>
		public static void RomanPixels(SpriteBatch sb, string roman, Rectangle r, Color c) {
			int w = 0;
			foreach (char ch in roman)
				w += (ch == 'V' ? 5 : 3) + 1;
			w = System.Math.Max(0, w - 1);
			int x = r.Center.X - w / 2, y = r.Center.Y - 3;
			foreach (char ch in roman) {
				var shape = ch == 'V' ? RomanV : RomanI;
				for (int py = 0; py < 7; py++)
					for (int px = 0; px < shape[py].Length; px++)
						if (shape[py][px] == '#')
							Rect(sb, new Rectangle(x + px, y + py, 1, 1), c);
				x += shape[0].Length + 1;
			}
		}

		/// <summary>
		/// Book text in a rectangle: full size, or, if it does not fit the width (minus <paramref name="pad"/> on each
		/// side), shrunk until it fits and centred vertically. Book pass only.
		/// </summary>
		public static void TextFit(SpriteBatch sb, string s, Rectangle r, Color c, bool center = false, int pad = 3) {
			if (string.IsNullOrEmpty(s))
				return;
			if (!bookText) {
				TextIn(sb, s, r, c);
				return;
			}
			float width = PixelFont.Measure(s);
			float k = width <= 0 ? 1f : System.Math.Min(1f, (r.Width - pad * 2) / width);
			float h = PixelFont.Height * k;
			float x = center ? r.Center.X - width * k / 2f : r.X + pad;
			PixelFont.Draw(sb, s, new Vector2(x, r.Y + (r.Height - h) / 2f), c, k);
		}

		/// <summary>Text centred in the rectangle (both axes).</summary>
		public static void TextIn(SpriteBatch sb, string s, Rectangle r, Color c, float scale = 1f) {
			if (bookText) {
				Text(sb, s, new Vector2(r.Center.X, r.Y + (r.Height - PixelFont.Height) / 2), c, scale, center: true);
				return;
			}
			float h = LineHeight(scale);
			Text(sb, s, new Vector2(r.Center.X, r.Y + (r.Height - h) / 2f + h * 0.12f), c, scale, center: true);
		}

		// --- Circles (for the wheel) ---

		static Texture2D disc;

		/// <summary>A soft white 128x128 circle, generated once (on the main thread when drawing).</summary>
		public static Texture2D Disc {
			get {
				if (disc == null || disc.IsDisposed) {
					const int size = 128;
					var data = new Color[size * size];
					float r = size / 2f - 1f;
					for (int y = 0; y < size; y++)
						for (int x = 0; x < size; x++) {
							float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f));
							float a = MathHelper.Clamp(r - d, 0f, 1f);
							data[y * size + x] = Color.White * a;
						}
					disc = new Texture2D(Main.graphics.GraphicsDevice, size, size);
					disc.SetData(data);
				}
				return disc;
			}
		}

		public static void Circle(SpriteBatch sb, Vector2 center, float radius, Color c) =>
			sb.Draw(Disc, center, null, c, 0f, new Vector2(64f), radius / 64f, SpriteEffects.None, 0f);

		public static void Unload() {
			var d = disc;
			disc = null;
			if (d != null)
				Main.QueueMainThreadAction(d.Dispose);
			icons.Clear();
			BookArt.Unload();
			PixelFont.Unload();
		}

		// --- Glyph icons ---

		static readonly Dictionary<Glyph, Asset<Texture2D>> icons = new();

		/// <summary>
		/// Glyph icon in a rectangle: its own art if present, else the icon of the vanilla placeholder item.
		/// </summary>
		static Asset<Texture2D> IconAsset(Glyph glyph) {
			if (!icons.TryGetValue(glyph, out var asset)) {
				asset = ModContent.HasAsset(glyph.IconTexture) ? ModContent.Request<Texture2D>(glyph.IconTexture, AssetRequestMode.ImmediateLoad) : null;
				icons[glyph] = asset;
			}
			return asset;
		}

		/// <summary>
		/// An icon drawn "full frame" (44x44 or 22x22, shown x2 in game) has its pixels exactly over the frame, so it
		/// fills the whole slot without a margin. 32x32 icons are drawn inside with a margin.
		/// </summary>
		public static bool IsFullSlotIcon(Glyph glyph) {
			var asset = IconAsset(glyph);
			if (asset == null)
				return false;
			int w = asset.Value.Width, h = asset.Value.Height;
			return w == h && (w == BookLayout.SlotSize || w == BookLayout.SlotSize * 2);
		}

		public static void Icon(SpriteBatch sb, Glyph glyph, Rectangle r, Color tint) {
			var asset = IconAsset(glyph);

			Texture2D tex;
			Rectangle frame;
			if (asset != null) {
				tex = asset.Value;
				frame = tex.Bounds;
			}
			else if (glyph.PlaceholderIcon > 0) {
				Main.instance.LoadItem(glyph.PlaceholderIcon);
				tex = TextureAssets.Item[glyph.PlaceholderIcon].Value;
				frame = Main.itemAnimations[glyph.PlaceholderIcon]?.GetFrame(tex) ?? tex.Frame();
			}
			else {
				string letter = glyph.DisplayName.Value.Length > 0 ? glyph.DisplayName.Value[..1] : "?";
				TextIn(sb, letter, r, tint, 1.1f);
				return;
			}

			float scale = Math.Min(r.Width / (float)frame.Width, r.Height / (float)frame.Height);
			if (asset == null)
				scale = Math.Min(scale, 1.2f * r.Width / 32f);   // do not enlarge vanilla icons much
			sb.Draw(tex, r.Center.ToVector2(), frame, tint, 0f, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
		}

		public enum SlotLook { Normal, Faded, Locked, Unknown, Empty, Hover }

		/// <summary>
		/// Glyph slot (22x22 art pixels): tier background + kind rim (or Slot_Empty for an empty one), icon, hover
		/// highlight (Slot_Hover 24x24 art or a gold frame), tier tag on a locked glyph.
		/// </summary>
		public static void Slot(SpriteBatch sb, Rectangle r, Glyph glyph, SlotLook look, GlyphKind? emptyKind = null) {
			var kind = glyph?.Kind ?? emptyKind ?? GlyphKind.Effect;
			bool blank = look is SlotLook.Empty or SlotLook.Unknown;
			var emptyArt = blank ? BookArt.Get(BookArt.SlotEmpty) : null;
			var tierBg = !blank && glyph != null ? BookArt.Get(BookArt.SlotBackground(glyph.Tier)) : null;
			var rim = tierBg == null ? null : BookArt.Get(kind switch {
				GlyphKind.Form => BookArt.RimForm,
				GlyphKind.Effect => BookArt.RimEffect,
				_ => BookArt.RimAugment,
			});

			if (tierBg != null && rim != null) {
				sb.Draw(tierBg, r, Color.White);
				sb.Draw(rim, r, Color.White);
			}
			else if (emptyArt != null) {
				sb.Draw(emptyArt, r, Color.White);
			}
			else {
				Rect(sb, r, blank ? PaperEdge : KindColor(kind));
				var inner = new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
				Rect(sb, inner, look == SlotLook.Hover ? Color.Lerp(Paper, Color.White, 0.35f) : PaperShade);
				Border(sb, inner, Color.Black * 0.12f);
			}

			if (glyph != null && look != SlotLook.Unknown) {
				float alpha = look is SlotLook.Faded or SlotLook.Locked ? 0.35f : 1f;
				int inset = IsFullSlotIcon(glyph) ? 0 : r.Width * 3 / 22;
				Icon(sb, glyph, new Rectangle(r.X + inset, r.Y + inset, r.Width - inset * 2, r.Height - inset * 2), Color.White * alpha);
			}
			if (look == SlotLook.Unknown && glyph != null) {
				// not learned: a dark silhouette of the icon on the blank slot
				int inset = IsFullSlotIcon(glyph) ? 0 : r.Width * 3 / 22;
				Icon(sb, glyph, new Rectangle(r.X + inset, r.Y + inset, r.Width - inset * 2, r.Height - inset * 2), new Color(60, 45, 30) * 0.45f);
			}
			if (look == SlotLook.Locked) {
				// Not of the book's tier: the whole glyph is darkened, the needed tier is a Roman numeral on top, with
				// a margin.
				var inner = new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
				Rect(sb, inner, Color.Black * 0.55f);
				RomanPixels(sb, Roman(glyph?.Tier ?? 0), inner, Stitch);
			}
			if (look == SlotLook.Hover) {
				var hover = BookArt.Get(BookArt.SlotHover);
				var outer = new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2);
				if (hover != null)
					sb.Draw(hover, outer, Color.White);
				else
					Border(sb, outer, Gold, 1);
			}
		}

		/// <summary>Mana and weight colours, as in the handbook (magic blue, dark gold).</summary>
		public static readonly Color ManaInk = new(92, 58, 200), WeightInk = new(176, 118, 0);

		/// <summary>
		/// Glyph tooltip line "Effect - tier V - mana 3 - weight 1": the start in the <paramref name="head"/> colour,
		/// mana and weight in their own colours. Uses the game's colour tags; the tooltip draws the outline itself.
		/// </summary>
		public static string MetaLine(string kindAndTier, int mana, int weight, Color head) {
			string T(string s, Color c) => $"[c/{c.Hex3()}:{s.Replace("]", ")")}]";
			string L(string key, object arg) => Terraria.Localization.Language.GetTextValue("Mods.ArcaneSyntax.Editor." + key, arg);
			return T(kindAndTier + " · ", head) + T(L("MetaMana", mana), ManaInk) + T(" · ", head) + T(L("MetaWeight", weight), WeightInk);
		}

		public static string Roman(int n) => n switch {
			1 => "I", 2 => "II", 3 => "III", 4 => "IV", 5 => "V", 6 => "VI", 7 => "VII", 8 => "VIII", 9 => "IX", 10 => "X", _ => n.ToString(),
		};

		/// <summary>
		/// Button (70x16 art pixels): art Button / _Hover / _Disabled or a leather stand-in; the label is drawn by
		/// code.
		/// </summary>
		public static bool Button(SpriteBatch sb, Rectangle r, string label, bool hover, bool enabled = true, int pad = 3) {
			var art = BookArt.Get(!enabled ? BookArt.ButtonDisabled : hover ? BookArt.ButtonHover : BookArt.Button);
			if (art != null) {
				sb.Draw(art, r, Color.White);
			}
			else {
				Rect(sb, r, !enabled ? Color.Lerp(Leather, PaperEdge, 0.5f) : hover ? LeatherLight : Leather);
				Border(sb, r, LeatherDark, 1);
				Rect(sb, new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 1), Color.White * 0.12f);
			}
			// the label stays inside the button: a long one is shrunk ("Inscribe x12")
			TextFit(sb, label, r, enabled ? Paper : PaperShade, center: true, pad: pad);
			return hover;
		}
	}
}
