using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Players;
using ArcaneSyntax.UI.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using static ArcaneSyntax.UI.Common.BookStyle;

namespace ArcaneSyntax.UI.Handbook
{
	/// <summary>
	/// The handbook inside the book (the "?" tab on the left): pages from HandBook.json drawn in book art pixels, as in
	/// the layout editor. A page is a column of blocks, top to bottom, with one shared gap (a tight one for a block
	/// with attach); if the column does not reach the bottom, the whole page text shrinks (not below 50%). Tabs on the
	/// right, arrows at the top. The book editor only calls <see cref="DrawTabs"/>, <see cref="DrawPages"/> and <see
	/// cref="Back"/>.
	/// </summary>
	public sealed class HandbookView
	{
		HandbookData data;
		string current = "b1";
		string topKey = "b1";
		bool used;

		/// <summary>The glyph under the cursor on the page; the editor shows its tooltip.</summary>
		public Glyph Hovered { get; private set; }

		HbSpread Spread => data.Spreads.TryGetValue(current, out var s) ? s : data.Spreads.Values.First();

		string culture;

		/// <summary>Data in the game's language; when the language changes, reread and lay the pages out again.</summary>
		void Ensure() {
			string now = Terraria.Localization.Language.ActiveCulture.Name;
			if (data != null && now == culture)
				return;
			culture = now;
			data = HandbookData.Load(now);
			layouts.Clear();
		}

		/// <summary>There is a level to go back to (inside the Forms, Effects or Augments section).</summary>
		public bool CanBack {
			get {
				Ensure();
				return Spread.Back;
			}
		}

		/// <summary>
		/// Opens the spread with this glyph's own page (its picture on a page, not inside an example chain). False if the
		/// handbook has no page for it.
		/// </summary>
		public bool ShowGlyph(Glyph glyph) {
			Ensure();
			foreach (var sp in data.Spreads.Values) {
				if (sp.IsTop)
					continue;
				foreach (var page in sp.Pages)
					foreach (var block in page.Blocks)
						if (block.Type == "img" && GlyphOf(block.Src) == glyph) {
							topKey = data.Group("b")?[0].Key ?? "b1";
							current = sp.Key;
							return true;
						}
			}
			return false;
		}

		public void Back() {
			Ensure();
			current = data.Spreads.ContainsKey(topKey) ? topKey : "b1";
			SoundEngine.PlaySound(SoundID.MenuTick);
		}

		// --- Colours ---

		static readonly Color Spell = new(124, 46, 170), Mana = new(92, 58, 200), Form = new(0, 92, 184),
			Effect = new(178, 24, 20), Aug = new(32, 120, 8), Weight = new(176, 118, 0), Arrow = new(154, 134, 100);

		static Color Tone(string key) => key switch {
			"spell" => Spell, "mana" => Mana, "form" => Form, "effect" => Effect, "aug" => Aug, "weight" => Weight,
			"faint" => InkFaint, "red" => InkRed, _ => Ink,
		};

		// --- Tabs on the right ---

		static readonly string[] Sections = { "Form", "Effect", "Augment" };

		/// <summary>
		/// Tabs on the right (under the cover, drawn before the spread): sections or "? I II III IV". A click switches.
		/// </summary>
		public void DrawTabs(SpriteBatch sb, Vector2 mouse, bool click, int tier) {
			Ensure();
			used = false;
			var sp = Spread;
			var leather = TabLeatherFor(tier);
			for (int i = 0; i < sp.Labels.Length; i++) {
				int x = 264, y = 12 + i * 15, w = sp.TabWidth;
				var hit = new Rectangle(268, y, w - 4, 13);
				bool cur = i == sp.Current, hover = !cur && hit.Contains(mouse.ToPoint());
				var fill = cur ? leather.Main : hover ? leather.Light : leather.Idle;
				var body = new Rectangle(x, y, w - 4, 13);
				Rect(sb, body, fill);
				Rect(sb, new Rectangle(x, y, w - 4, 1), leather.Dark);   // outline on top, bottom and left; on the right the ribbon turns into a tip
				Rect(sb, new Rectangle(x, y + 12, w - 4, 1), leather.Dark);
				Rect(sb, new Rectangle(x, y, 1, 13), leather.Dark);
				for (int k = 0; k < 5; k++) {   // arrow-shaped tip with an outline
					Rect(sb, new Rectangle(x + w - 4 + k, y + k, 1, 13 - k * 2), leather.Dark);
					if (k < 4)
						Rect(sb, new Rectangle(x + w - 4 + k, y + 1 + k, 1, 11 - k * 2), fill);
				}

				float width = PixelFont.Measure(sp.Labels[i]);
				float avail = w - 12f;
				float scale = width <= 0 ? 0.625f : Math.Min(0.625f, avail / width);
				float cx = (268 + x + w - 4) / 2f;
				PixelFont.Draw(sb, sp.Labels[i], new Vector2(cx - width * scale / 2f, y + (13 - 8 * scale) / 2f), Paper, scale);

				if (click && hit.Contains(mouse.ToPoint()) && !cur) {
					used = true;
					TabClicked(sp, i);
					SoundEngine.PlaySound(SoundID.MenuTick);
					break;
				}
			}
		}

		void TabClicked(HbSpread sp, int i) {
			if (sp.IsTop) {
				if (i <= 1) {
					current = data.Group(i == 0 ? "b" : "rc")?[0].Key ?? current;
				}
				else if (i - 2 < Sections.Length && data.Group(Sections[i - 2] + "_0") is { } list) {
					topKey = current;
					current = list[0].Key;
				}
				return;
			}
			if (data.Group(sp.Kind + "_" + i) is { } tierList)
				current = tierList[0].Key;
		}

		// --- Pages ---

		readonly Dictionary<(string, int), PageLayout> layouts = new();

		sealed class Line
		{
			public readonly List<(string Text, string Key)> Frags = new();
			public float Width;
		}

		sealed class LayoutItem
		{
			public HbBlock Block;
			public float Y, H, Scale;
			public List<Line> Lines;
		}

		sealed class PageLayout
		{
			public HbPage Page;
			public List<LayoutItem> Items = new();
		}

		const float Leading = 2f;

		static float LineStep(float scale) => 8f * scale + Leading;

		static readonly Regex Markup = new(@"\[(spell|mana|form|effect|aug|weight):([^\]]*)\]", RegexOptions.Compiled);

		/// <summary>
		/// Markup [key:text] -> words, each piece in its own colour (a word glued to punctuation is not split).
		/// </summary>
		static List<List<(string Text, string Key)>> Words(string text) {
			var chars = new List<(char C, string Key)>();
			int pos = 0;
			foreach (Match m in Markup.Matches(text)) {
				foreach (char c in text[pos..m.Index])
					chars.Add((c, null));
				foreach (char c in m.Groups[2].Value)
					chars.Add((c, m.Groups[1].Value));
				pos = m.Index + m.Length;
			}
			foreach (char c in text[pos..])
				chars.Add((c, null));

			var words = new List<List<(string, string)>>();
			List<(string, string)> word = null;
			foreach (var (c, key) in chars) {
				if (c == ' ') {
					word = null;
					continue;
				}
				if (word == null)
					words.Add(word = new List<(string, string)>());
				if (word.Count > 0 && word[^1].Item2 == key)
					word[^1] = (word[^1].Item1 + c, key);
				else
					word.Add((c.ToString(), key));
			}
			return words;
		}

		static List<Line> Wrap(string text, float scale, float width) {
			var lines = new List<Line>();
			var line = new Line();
			float space = PixelFont.Measure(" ") * scale;
			foreach (var word in Words(text)) {
				float w = word.Sum(f => PixelFont.Measure(f.Text)) * scale;
				if (line.Frags.Count > 0 && line.Width + space + w > width) {
					lines.Add(line);
					line = new Line();
				}
				if (line.Frags.Count > 0) {
					line.Frags.Add((" ", null));
					line.Width += space;
				}
				line.Frags.AddRange(word);
				line.Width += w;
			}
			if (line.Frags.Count > 0)
				lines.Add(line);
			return lines;
		}

		/// <summary>Size of a block's picture in book px: glyph = slot 22 x s, item = native size x s.</summary>
		static Vector2 ImageSize(string src, float s) {
			if (GlyphOf(src) != null)
				return new Vector2(BookLayout.SlotSize * s);
			var tex = ItemTexture(src);
			return tex == null ? new Vector2(16 * s) : new Vector2(tex.Width, tex.Height) * s;
		}

		static float ChainWidth(HbBlock b) {
			float w = 0;
			foreach (var src in b.Items)
				w += ImageSize(src, b.S).X;
			return w + Math.Max(0, b.Items.Length - 1) * b.Gap;
		}

		PageLayout Layout(HbSpread sp, int index) {
			if (layouts.TryGetValue((sp.Key, index), out var cached))
				return cached;
			var page = sp.Pages[index];
			PageLayout best = null;
			for (float k = 1f; k >= 0.5f - 1e-4f; k -= 1f / 32f) {
				best = Build(page, k, out float bottom);
				if (bottom <= page.Bottom)
					break;
			}
			return layouts[(sp.Key, index)] = best;
		}

		static PageLayout Build(HbPage page, float k, out float bottom) {
			var layout = new PageLayout { Page = page };
			float y = page.Y;
			for (int i = 0; i < page.Blocks.Count; i++) {
				var b = page.Blocks[i];
				if (i > 0)
					y += b.Attach ? page.Inner : page.Gap;
				var item = new LayoutItem { Block = b, Y = y, Scale = b.S * k };
				switch (b.Type) {
					case "text":
						item.Lines = Wrap(b.Text, item.Scale, page.W);
						item.H = Math.Max(0, item.Lines.Count * LineStep(item.Scale) - Leading);
						break;
					case "img":
						item.H = ImageSize(b.Src, b.S).Y;
						break;
					case "chain":
						item.H = b.Items.Length == 0 ? 0 : b.Items.Max(s => ImageSize(s, b.S).Y);
						break;
					default:
						item.H = 1;
						break;
				}
				layout.Items.Add(item);
				y += item.H;
			}
			bottom = y;
			return layout;
		}

		/// <summary>Pages of the spread and the arrows. Drawn after the spread, in book art pixels.</summary>
		public void DrawPages(SpriteBatch sb, Vector2 mouse, bool click) {
			Ensure();
			Hovered = null;
			var sp = Spread;
			var knowledge = Main.LocalPlayer.GetModPlayer<SpellbookPlayer>();
			for (int i = 0; i < sp.Pages.Count; i++) {
				var layout = Layout(sp, i);
				foreach (var item in layout.Items)
					DrawItem(sb, layout.Page, item, mouse, knowledge);
			}
			DrawArrows(sb, sp, mouse, click);
		}

		void DrawItem(SpriteBatch sb, HbPage page, LayoutItem item, Vector2 mouse, SpellbookPlayer knowledge) {
			var b = item.Block;
			switch (b.Type) {
				case "text": {
					var color = Tone(b.Color);
					float step = LineStep(item.Scale);
					for (int i = 0; i < item.Lines.Count; i++) {
						var line = item.Lines[i];
						float x = page.X + (b.Center ? (page.W - line.Width) / 2f : 0f), y = item.Y + i * step;
						foreach (var (text, key) in line.Frags) {
							PixelFont.Draw(sb, text, new Vector2(x, y), key == null ? color : Tone(key), item.Scale);
							x += PixelFont.Measure(text) * item.Scale;
						}
					}
					break;
				}
				case "img": {
					var size = ImageSize(b.Src, b.S);
					float x = page.X + (b.Center ? (page.W - size.X) / 2f : 0f);
					DrawImage(sb, b.Src, new Rectangle((int)Math.Round(x), (int)Math.Round(item.Y), (int)Math.Round(size.X), (int)Math.Round(size.Y)), mouse, knowledge);
					break;
				}
				case "chain": {
					float x = page.X + (b.Center ? (page.W - ChainWidth(b)) / 2f : 0f);
					for (int i = 0; i < b.Items.Length; i++) {
						var size = ImageSize(b.Items[i], b.S);
						// icons in a row are centred on the row's height
						float y = item.Y + (item.H - size.Y) / 2f;
						DrawImage(sb, b.Items[i], new Rectangle((int)Math.Round(x), (int)Math.Round(y), (int)Math.Round(size.X), (int)Math.Round(size.Y)), mouse, knowledge);
						x += size.X;
						if (i < b.Items.Length - 1) {
							if (!b.Plain)
								Chevron(sb, (int)Math.Round(x + (b.Gap - 3) / 2f), (int)Math.Round(item.Y + item.H / 2f - 2.5f));
							x += b.Gap;
						}
					}
					break;
				}
				case "line":
					Rect(sb, new Rectangle(page.X, (int)Math.Round(item.Y), b.W, 1), PaperEdge);
					break;
			}
		}

		static readonly string[] ChevronPixels = { "#..", ".#.", "..#", ".#.", "#.." };

		/// <summary>The "&gt;" between icons: 3x5 pixels.</summary>
		static void Chevron(SpriteBatch sb, int x, int y) {
			for (int py = 0; py < 5; py++)
				for (int px = 0; px < 3; px++)
					if (ChevronPixels[py][px] == '#')
						Rect(sb, new Rectangle(x + px, y + py, 1, 1), Arrow);
		}

		void DrawImage(SpriteBatch sb, string src, Rectangle r, Vector2 mouse, SpellbookPlayer knowledge) {
			var glyph = GlyphOf(src);
			if (glyph != null) {
				Slot(sb, r, glyph, SlotLook.Normal);
				if (!knowledge.Knows(glyph))   // an unlearned glyph is visible but strongly darkened
					Rect(sb, new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), Color.Black * 0.6f);
				if (r.Contains(mouse.ToPoint()))
					Hovered = glyph;
				return;
			}
			if (ItemTexture(src) is { } tex)
				sb.Draw(tex, r, Color.White);
		}

		// --- Page arrows ---

		void DrawArrows(SpriteBatch sb, HbSpread sp, Vector2 mouse, bool click) {
			var art = BookArt.Get("PageArrow");
			var list = data.Group(sp.Group);
			foreach (var a in sp.Arrows) {
				var r = new Rectangle(a.X, a.Y, art?.Width ?? 16, art?.Height ?? 9);
				var zone = r;
				zone.Inflate(2, 2);
				bool hover = zone.Contains(mouse.ToPoint());
				if (art != null)
					sb.Draw(art, r, null, Color.White * (hover ? 1f : 0.5f), 0f, Vector2.Zero,
						a.Flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
				if (click && hover && !used && list != null) {
					int to = list.IndexOf(sp) + (a.Flip ? -1 : 1);
					if (to >= 0 && to < list.Count) {
						used = true;
						current = list[to].Key;
						SoundEngine.PlaySound(SoundID.MenuTick);
						return;
					}
				}
			}
		}

		// --- Pictures from the layout editor's file names ---

		static Dictionary<string, Glyph> byClass;

		public static void Unload() => byClass = null;

		/// <summary>"a/g/HarmEffect.png" is a glyph icon by class name; null if it is not a glyph.</summary>
		static Glyph GlyphOf(string src) {
			if (src == null || !src.StartsWith("a/g/"))
				return null;
			byClass ??= GlyphRegistry.All.ToDictionary(g => g.GetType().Name);
			return byClass.TryGetValue(Path.GetFileNameWithoutExtension(src), out var g) ? g : null;
		}

		static readonly string[] Books = { "Novice", "Apprentice", "Mage", "Archmage", "GreatestWizard" };
		static readonly string[] Romans = { "I", "II", "III", "IV", "V" };

		/// <summary>"a/i/book2.png" and the like are mod items (drawn at native size x s).</summary>
		static Texture2D ItemTexture(string src) {
			string name = Path.GetFileNameWithoutExtension(src ?? "");
			int tier = name.Length > 0 && char.IsDigit(name[^1]) ? name[^1] - '0' : 0;
			int i = Math.Clamp(tier, 1, 5) - 1;
			return name.TrimEnd('1', '2', '3', '4', '5') switch {
				"desk" => BookArt.GetAt("ArcaneSyntax/Items/Forge/GlyphForge"),
				"book" => BookArt.BookIcon(tier),
				"seal" => BookArt.GetAt($"ArcaneSyntax/Items/BookSeals/{Books[i]}Seal"),
				"scroll" => BookArt.ScrollIcon(tier),
				"blank" => BookArt.GetAt($"ArcaneSyntax/Items/Forge/BlankGlyph{Romans[i]}"),
				"paper" => BookArt.GetAt("ArcaneSyntax/Items/Scrolls/ScrollPaper"),
				"mana" => BookArt.GetAt("ArcaneSyntax/Assets/UI/Book/Mana"),
				"weight" => BookArt.GetAt("ArcaneSyntax/Assets/UI/Book/Weight"),
				_ => null,
			};
		}
	}
}
