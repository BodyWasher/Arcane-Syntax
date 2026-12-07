using System.Collections.Generic;
using System.Linq;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Players;
using ArcaneSyntax.UI.Common;
using ArcaneSyntax.UI.Handbook;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using static ArcaneSyntax.UI.Common.BookStyle;

namespace ArcaneSyntax.UI.Editor
{
	/// <summary>
	/// Spell editor: the book in art pixels (BookLayout, 288x204), a whole-number scale, centred on screen. Forms and
	/// augments on the left, effects on the right, the chain and mana at the bottom of the left page, bookmarks 1-10
	/// outside on the right, name and buttons on the strip. Descriptions and refusal reasons use the vanilla tooltip at
	/// the cursor. Input is handled right in the drawing, like the vanilla inventory.
	/// </summary>
	public class SpellbookEditor
	{
		const int Width = BookLayout.Width;
		const int Height = BookLayout.Height;
		const int SlotSize = BookLayout.SlotSize;

		public bool Open { get; private set; }
		public bool Typing { get; private set; }

		BookLimits book;
		int page;

		/// <summary>The handbook page (lower tab on the left) is open instead of the spells (upper tab).</summary>
		bool help;
		readonly HandbookView handbook = new();
		string nameDraft = "";

		// input of this frame
		bool click, rightClick;
		Vector2 mouse;

		// scale and top-left of the book on screen (for switching to the small glyph scale)
		float bookScale;
		Point bookOrigin;

		// scrolling of the library sections: first visible row
		readonly Dictionary<GlyphKind, int> scroll = new();

		static string L(string key, params object[] args) => Language.GetTextValue("Mods.ArcaneSyntax.Editor." + key, args);

		/// <summary>
		/// Scribe mode (RMB on the Scribe's Desk): instead of the book's pages, the scroll draft of this tier; the
		/// whole library on the left page, the right page is the scroll with weight, mana, price and the number of
		/// scrolls.
		/// </summary>
		bool scribe;

		/// <summary>How many scrolls to inscribe per click.</summary>
		int scribeCount = 1;

		/// <summary>The section whose slider is being dragged with the mouse.</summary>
		GlyphKind? draggingBar;

		/// <summary>Effect library filter (null: all).</summary>
		EffectCategory? effectFilter;

		public void Show(BookLimits limits, int startPage) {
			book = limits;
			page = System.Math.Clamp(startPage, 0, limits.Pages - 1);
			scribe = false;
			Open = true;
			Typing = false;
			SoundEngine.PlaySound(SoundID.MenuOpen);
		}

		/// <summary>Open the book in scribe mode (the scroll is written with the book of this tier).</summary>
		public void ShowScribe(BookLimits limits) {
			book = limits;
			page = System.Math.Clamp(page, 0, limits.Pages - 1);
			scribe = true;
			help = false;
			scribeCount = 1;
			Open = true;
			Typing = false;
			SoundEngine.PlaySound(SoundID.MenuOpen);
		}

		/// <summary>The spell being edited: a book page or the scroll draft.</summary>
		Spell Current(SpellbookPlayer books) => scribe ? books.ScrollDraftOf(book.Tier) : books.PagesOf(book)[page];

		/// <summary>Chain limits: the book or a scroll of this book (+4 slots).</summary>
		BookLimits ChainLimits => scribe ? book.ForScroll : book;

		public void Hide() {
			if (!Open)
				return;
			StopTyping();
			Open = false;
			SoundEngine.PlaySound(SoundID.MenuClose);
		}

		void StartTyping(Spell spell) {
			Typing = true;
			nameDraft = spell.Name;
		}

		void StopTyping() {
			if (!Typing)
				return;
			Typing = false;
			Current(Main.LocalPlayer.GetModPlayer<SpellbookPlayer>()).SetName(nameDraft.Trim());
		}

		static bool KeyPressed(Keys key) => Main.keyState.IsKeyDown(key) && !Main.oldKeyState.IsKeyDown(key);

		bool Hover(Rectangle r) => r.Contains(mouse.ToPoint());

		/// <summary>Whether a point in book pixels is over the book, its strip or any of its tabs.</summary>
		bool OverBook(Vector2 m) {
			bool In(Rectangle r) => r.Contains(m.ToPoint());
			return In(BookLayout.Book) || In(new Rectangle(0, 180, 268, 24)) || !scribe && In(new Rectangle(264, 10, 24, 152))
				|| In(scribe ? BookLayout.ModeTabsScribe : BookLayout.ModeTabs) || help && In(new Rectangle(264, 10, 44, 104))
				|| !scribe && !help && In(new Rectangle(150, -10, 102, 10));   // effect filter tabs
		}

		/// <summary>The mouse is over the open book now (last frame's placement): the UI drawn under it must not take clicks.</summary>
		public bool MouseOverBook => Open && bookScale > 0f && OverBook((Main.MouseScreen - bookOrigin.ToVector2()) / bookScale);

		bool Clicked(Rectangle r) => click && Hover(r);

		public void Draw(SpriteBatch sb) {
			var player = Main.LocalPlayer;
			var books = player.GetModPlayer<SpellbookPlayer>();
			if (player.dead || scribe && !books.NearScribeDesk) {
				Hide();   // walked away from the desk: the scribe window closes, like a chest
				return;
			}

			// The 288x204 art-pixel canvas takes about 75% of the screen height, exactly centred, regardless of the
			// game's UI scale. Book text is the pixel font in the same pixels.
			float scale = BookScale();
			var origin = new Point((int)((Main.screenWidth - Width * scale) / 2), (int)((Main.screenHeight - Height * scale) / 2));
			sb.End();
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None,
				RasterizerState.CullCounterClockwise, null, Matrix.CreateScale(scale) * Matrix.CreateTranslation(origin.X, origin.Y, 0f));
			BeginBookText();

			bookScale = scale;
			bookOrigin = origin;
			mouse = (Main.MouseScreen - origin.ToVector2()) / scale;
			click = Main.mouseLeft && Main.mouseLeftRelease;
			rightClick = Main.mouseRight && Main.mouseRightRelease;
			tooltip = null;

			var spell = Current(books);
			var chain = spell.Resolve();
			var bookRect = BookLayout.Book;
			bool overUi = OverBook(mouse);
			if (overUi)
				player.mouseInterface = true;
			if (!Main.mouseLeft)
				draggingBar = null;

			// bookmarks go under the cover: spell pages stick out to the right (not for a scroll), modes to the left
			if (help)
				handbook.DrawTabs(sb, mouse, click, book.Tier);
			else if (!scribe)
				DrawTabs(sb, books);
			DrawModeTabs(sb);

			// background: book + strip (Spread.png) or a stand-in drawn by code
			Rect(sb, new Rectangle(2, 2, bookRect.Width, bookRect.Height), Color.Black * 0.35f);
			if (BookArt.SpreadFor(book.Tier) is { } spread) {
				// drawn at its own size, not stretched: the canvas is 288 wide (bookmarks on the right), the file is
				// only the book and strip (269x204)
				sb.Draw(spread, new Rectangle(0, 0, spread.Width, spread.Height), Color.White);
			}
			else {
				DrawCover(sb, bookRect);
				DrawPage(sb, BookLayout.LeftPage);
				DrawPage(sb, BookLayout.RightPage);
				var bar = new Rectangle(4, 183, 260, 19);
				Rect(sb, bar, Leather);
				Border(sb, bar, LeatherDark);
			}

			if (help) {
				handbook.DrawPages(sb, mouse, click);
				if (handbook.Hovered != null)
					tooltip = GlyphTooltip(handbook.Hovered, SpellCheck.Fine);
			}
			else {
				DrawLibrary(sb, books, chain, spell);
				if (scribe)
					DrawScroll(sb, books, chain, spell);
				else
					DrawChain(sb, books, chain, spell);
				DrawBar(sb, books, spell);
			}


			if (Typing)
				UpdateTyping();

			if (click && overUi)
				ConsumeClick();
			if (rightClick && overUi)
				Main.mouseRightRelease = false;
			if (overUi)
				PlayerInput.LockVanillaMouseScroll("ArcaneSyntax/SpellbookEditor");

			// return the batch to screen pixels (what the interface layer expects)
			sb.End();
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None,
				RasterizerState.CullCounterClockwise, null, Matrix.Identity);
			EndBookText();

			// the tooltip at the cursor is the vanilla one, drawn by the Mouse Text layer
			if (tooltip != null)
				Main.hoverItemName = tooltip;

		}

		string tooltip;

		/// <summary>Share of the screen for the book: by height and by width.</summary>
		const float ScreenShareY = 0.75f, ScreenShareX = 0.85f;

		/// <summary>
		/// Book scale: about 75% of the screen height. If it is close to a whole number (difference under 0.25) the
		/// whole number is used, so pixels are even (1080p: x4); otherwise fractional: the book is UI, slight pixel
		/// unevenness is acceptable.
		/// </summary>
		static float BookScale() {
			float s = System.Math.Min(Main.screenHeight * ScreenShareY / Height, Main.screenWidth * ScreenShareX / Width);
			float k = (float)System.Math.Round(s);
			if (k >= 1f && System.Math.Abs(s - k) < 0.25f)
				return k;
			return System.Math.Max(1f, s);
		}

		static void ConsumeClick() => Main.mouseLeftRelease = false;

		static string Hex(Color c) => $"{c.R:X2}{c.G:X2}{c.B:X2}";

		static string Tinted(string text, Color c) => $"[c/{Hex(c)}:{text.Replace("]", ")")}]";

		static readonly Color TipForm = new(110, 170, 255), TipEffect = new(255, 122, 106), TipAugment = new(124, 222, 100);
		static readonly Color TipMeta = new(140, 185, 255), TipGrey = new(190, 190, 190), TipRed = new(255, 110, 100);

		/// <summary>
		/// Glyph tooltip: name in the kind's colour, kind/tier/mana/weight (mana and weight in their own colours),
		/// description, why it cannot be placed.
		/// </summary>
		string GlyphTooltip(Glyph g, SpellCheck block, string extra = null) {
			var color = g.Kind switch { GlyphKind.Form => TipForm, GlyphKind.Effect => TipEffect, _ => TipAugment };
			var lines = new List<string> {
				Tinted(g.DisplayName.Value, color),
				MetaLine(L("Meta", L("Kind" + g.Kind + "One"), Roman(g.Tier)), g.ManaCost, g.CastWeight, TipMeta),
			};
			if (g.Description.Value.Length > 0)
				lines.Add(g.Description.Value);
			if (!block.Ok)
				lines.Add(Tinted(block.Text(), TipRed));
			if (extra != null)
				lines.Add(Tinted(extra, TipGrey));
			return string.Join("\n", lines);
		}

		// --- Background stand-in (if there is no Spread.png) ---

		static void DrawCover(SpriteBatch sb, Rectangle c) {
			Rect(sb, c, LeatherDark);
			Rect(sb, new Rectangle(c.X + 1, c.Y + 1, c.Width - 2, c.Height - 2), Leather);
			Rect(sb, new Rectangle(c.Center.X - 6, c.Y, 12, c.Height), LeatherDark);
			foreach (var p in new[] { new Point(c.X, c.Y), new Point(c.Right - 8, c.Y), new Point(c.X, c.Bottom - 8), new Point(c.Right - 8, c.Bottom - 8) }) {
				Rect(sb, new Rectangle(p.X, p.Y, 8, 8), Gold);
				Rect(sb, new Rectangle(p.X + 2, p.Y + 2, 4, 4), Leather);
			}
		}

		static void DrawPage(SpriteBatch sb, Rectangle r) {
			Rect(sb, new Rectangle(r.X - 1, r.Y + 1, r.Width + 2, r.Height), PaperEdge);
			Rect(sb, r, Paper);
			Border(sb, r, PaperEdge);
		}

		// --- Bookmarks ---

		void DrawTabs(SpriteBatch sb, SpellbookPlayer books) {
			for (int i = 0; i < SpellbookPlayer.MaxPages; i++) {
				var tab = BookLayout.Tab(i);
				var label = BookLayout.TabLabel(i);
				bool open = i < book.Pages;
				bool current = i == page;
				bool hover = open && !current && Hover(label);
				var tabArt = BookArt.ForTier(!open ? BookArt.TabLocked : current ? BookArt.TabCurrent : hover ? BookArt.TabHover : BookArt.Tab, book.Tier);
				if (tabArt != null) {
					sb.Draw(tabArt, tab, Color.White);
				}
				else {
					var fill = current ? Leather : open ? (hover ? LeatherLight : new Color(150, 110, 72)) : new Color(110, 86, 60);
					Rect(sb, new Rectangle(tab.X, tab.Y, tab.Width - 4, tab.Height), fill);
					Border(sb, new Rectangle(tab.X, tab.Y, tab.Width - 4, tab.Height), LeatherDark);
					for (int k = 0; k < 4; k++)   // arrow tip at the end of the ribbon
						Rect(sb, new Rectangle(tab.Right - 4 + k, tab.Y + 2 + k, 1, tab.Height - 4 - k * 2), fill);
				}
				Text(sb, (i + 1).ToString(), new Vector2(label.Center.X, label.Y + 3), open ? Paper : new Color(190, 170, 140), 1f, center: true);
				if (i == books.SelectedFor(book) && open)
					Rect(sb, new Rectangle(label.X + 2, label.Bottom - 2, label.Width - 6, 1), Gold);
				if (open && Clicked(label) && !current) {
					StopTyping();
					page = i;
					SoundEngine.PlaySound(SoundID.MenuTick);
				}
			}
		}

		// --- Mode tabs on the left: spells (book) and handbook (?) ---

		static readonly string[] BookIcon = { "######.", "#....##", "#.##.##", "#....##", "#.##.##", "#....##", "######." };

		static readonly string[] BackIcon = { "..#....", ".##....", "#######", ".##..##", "..#...#", ".....##", "..####." };

		static readonly string[] ScrollIcon = { ".#####.", "#.....#", ".#####.", "..#.#..", ".#####.", "#.....#", ".#####." };

		/// <summary>Tabs on the left: book (spells), "?" (handbook) and, in scribe mode, the scroll.</summary>
		void DrawModeTabs(SpriteBatch sb) {
			int count = scribe ? 3 : 2;
			for (int i = 0; i < count; i++) {
				var tab = BookLayout.ModeTab(i);
				var label = BookLayout.ModeTabLabel(i);
				bool current = i == 1 ? help : !help && (i == 2) == scribe;
				bool hover = !current && Hover(label);
				var leather = TabLeatherFor(book.Tier);   // tabs in the colour of the book's leather
				var fill = current ? leather.Main : hover ? leather.Light : leather.Idle;
				Rect(sb, new Rectangle(tab.X + 4, tab.Y, tab.Width - 4, tab.Height), fill);
				Border(sb, new Rectangle(tab.X + 4, tab.Y, tab.Width - 4, tab.Height), leather.Dark);
				// no arrow tip on the left: it made the tabs look humped. The book and scroll tabs are scaled-down
				// item icons of their tier; without art, pixels drawn by code
				bool back = i == 0 && help && handbook.CanBack;   // inside a handbook section the top tab means "back"
				var art = back ? null : i == 0 ? BookArt.BookIcon(book.Tier) : i == 2 ? BookArt.ScrollIcon(book.Tier) : null;
				if (back) {
					int x0 = label.Center.X - 3, y0 = label.Center.Y - 3;
					for (int y = 0; y < BackIcon.Length; y++)
						for (int x = 0; x < BackIcon[y].Length; x++)
							if (BackIcon[y][x] == '#')
								Rect(sb, new Rectangle(x0 + x, y0 + y, 1, 1), Paper);
				}
				else if (art != null) {
					float k = System.Math.Min((label.Width - 4f) / art.Width, (label.Height - 2f) / art.Height);
					var size = new Vector2(art.Width, art.Height) * k;
					sb.Draw(art, new Vector2(label.Center.X - size.X / 2f, label.Center.Y - size.Y / 2f), null, Color.White,
						0f, Vector2.Zero, k, SpriteEffects.None, 0f);
				}
				else if (i != 1) {
					var icon = i == 0 ? BookIcon : ScrollIcon;
					int x0 = label.Center.X - 3, y0 = label.Center.Y - 3;
					for (int y = 0; y < icon.Length; y++)
						for (int x = 0; x < icon[y].Length; x++)
							if (icon[y][x] == '#')
								Rect(sb, new Rectangle(x0 + x, y0 + y, 1, 1), Paper);
				}
				else {
					TextIn(sb, "?", label, Paper);
				}
				if (back && Clicked(label)) {
					handbook.Back();
				}
				else if (Clicked(label) && !current) {
					StopTyping();
					help = i == 1;
					if (i == 0)
						scribe = false;   // from scribe mode back to the book (the page is the active spell)
					SoundEngine.PlaySound(SoundID.MenuTick);
				}
			}
		}

		// --- Small scale (glyphs) ---

		/// <summary>Switch the batch to the book scale x <paramref name="factor"/> (1 = book, Small = glyphs).</summary>
		void Space(SpriteBatch sb, float factor) {
			sb.End();
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None,
				RasterizerState.CullCounterClockwise, null,
				Matrix.CreateScale(bookScale * factor) * Matrix.CreateTranslation(bookOrigin.X, bookOrigin.Y, 0f));
		}

		bool HoverS(Rectangle r, float scale = BookLayout.Small) => r.Contains((mouse / scale).ToPoint());

		// --- Library: forms and augments on the left, effects on the right ---

		void DrawLibrary(SpriteBatch sb, SpellbookPlayer books, List<Glyph> chain, Spell spell) {
			var knowledge = Main.LocalPlayer.GetModPlayer<GlyphKnowledgePlayer>();
			var built = chain.Where(c => c != null).ToList();
			var limits = ChainLimits;
			foreach (var kind in new[] { GlyphKind.Form, GlyphKind.Augment, GlyphKind.Effect }) {
				var sec = BookLayout.SectionOf(kind, scribe);
				var glyphs = LibraryOrder(GlyphRegistry.OfKind(kind), books, knowledge);
				if (kind == GlyphKind.Effect && !scribe) {
					DrawEffectFilters(sb);
					if (effectFilter is EffectCategory only)
						glyphs = glyphs.Where(g => g is EffectGlyph e && e.Category == only).ToList();
				}
				int cols = sec.Columns, step = BookLayout.LibraryStepS;
				int rows = (glyphs.Count + cols - 1) / cols;
				int maxRow = System.Math.Max(0, rows - sec.Rows);
				int first = System.Math.Clamp(scroll.GetValueOrDefault(kind), 0, maxRow);

				Text(sb, L("Kind" + kind), sec.Label, Ink);
				first = ScrollArrows(sb, sec, first, maxRow);
				first = ScrollBar(sb, kind, sec, first, maxRow, rows);

				var area = new Rectangle(sec.GridS.X - 2, sec.GridS.Y - 2, cols * step + 2, sec.Rows * step + 2);
				if (maxRow > 0 && HoverS(area, sec.Scale) && PlayerInput.ScrollWheelDeltaForUI != 0) {
					first = System.Math.Clamp(first - System.Math.Sign(PlayerInput.ScrollWheelDeltaForUI), 0, maxRow);
					PlayerInput.ScrollWheelDeltaForUI = 0;
				}
				scroll[kind] = first;

				Space(sb, sec.Scale);
				for (int i = first * cols; i < System.Math.Min(glyphs.Count, (first + sec.Rows) * cols); i++) {
					var g = glyphs[i];
					int k = i - first * cols;
					var r = new Rectangle(sec.GridS.X + k % cols * step, sec.GridS.Y + k / cols * step, SlotSize, SlotSize);
					bool known = books.Knows(g);
					bool tierOk = g.BookTier <= book.Tier;
					// a form is already placed and another one was clicked: replace the first without rebuilding the
					// chain
					bool swapForm = g is FormGlyph && built.Count > 0 && built[0] is FormGlyph && built[0] != g;
					List<Glyph> swapped = null;
					if (swapForm) {
						swapped = new List<Glyph>(built) { [0] = g };
					}
					var check = !known || !tierOk ? SpellCheck.Fine
						: swapForm ? SpellRules.Check(swapped, limits, books.Knows, complete: false)
						: SpellRules.CheckAppend(built, g, limits, books.Knows);
					bool hover = HoverS(r, sec.Scale);

					var look = !known ? SlotLook.Unknown : !tierOk ? SlotLook.Locked : !check.Ok ? SlotLook.Faded : hover ? SlotLook.Hover : SlotLook.Normal;
					Slot(sb, r, g, look);
					if (hover && look == SlotLook.Faded)
						Border(sb, new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Gold * 0.6f, 1);
					if (knowledge.IsFresh(g)) {
						if (hover)
							knowledge.Seen(g);
						else
							FreshMark(sb, r);
					}

					if (hover)
						tooltip = known ? GlyphTooltip(g, !tierOk ? new SpellCheck(SpellError.TierLocked, -1, g) : check) : GlyphTooltip(g, SpellCheck.Fine, L("UnknownGlyph"));
					if (hover && rightClick)
						OpenInHandbook(g);
					if (hover && click && known && tierOk && check.Ok) {
						if (swapForm)
							spell.SetGlyphs(swapped);
						else
							spell.Add(g);
						SoundEngine.PlaySound(SoundID.MenuTick);
					}
				}
				Space(sb, 1f);
			}
		}

		static readonly (EffectCategory? Category, string Name, string[] Icon)[] Filters = {
			(null, "All", new[] { "#####", "#...#", "#.#.#", "#...#", "#####" }),
			(EffectCategory.Damage, "Damage", new[] { "#...#", ".#.#.", "..#..", ".#.#.", "#...#" }),
			(EffectCategory.States, "States", new[] { "..#..", ".###.", "#####", ".###.", "..#.." }),
			(EffectCategory.Buffs, "Buffs", new[] { "..#..", "..#..", "#####", "..#..", "..#.." }),
			(EffectCategory.World, "World", new[] { ".###.", "#.#.#", "#####", "#.#.#", ".###." }),
		};

		/// <summary>
		/// Filter tabs sticking out above the right page: all effects, or one category. Art: <c>FilterTab</c>,
		/// <c>FilterTab_Current</c> and the icons <c>Filter_&lt;Name&gt;</c> in <c>Assets/UI/Book</c>; drawn in code until then.
		/// </summary>
		void DrawEffectFilters(SpriteBatch sb) {
			for (int i = 0; i < Filters.Length; i++) {
				var (cat, name, icon) = Filters[i];
				var r = BookLayout.FilterTab(i);
				bool current = effectFilter == cat;
				bool hover = !current && Hover(r);
				var art = BookArt.ForTier(current ? BookArt.FilterTabCurrent : BookArt.FilterTab, book.Tier);
				if (art != null)
					sb.Draw(art, new Vector2(r.X, r.Y), hover ? Color.Lerp(Color.White, Gold, 0.3f) : Color.White);
				else {
					var leather = TabLeatherFor(book.Tier);
					Rect(sb, r, current ? leather.Light : hover ? Color.Lerp(leather.Main, leather.Light, 0.5f) : leather.Main);
					Border(sb, r, LeatherDark);
					if (current)
						Rect(sb, new Rectangle(r.X + 2, r.Bottom - 2, r.Width - 4, 1), Gold);
				}
				var iconArt = BookArt.Get("Filter_" + name);
				if (iconArt != null)
					sb.Draw(iconArt, new Vector2(r.Center.X - iconArt.Width / 2, r.Y + (r.Height - iconArt.Height) / 2 - 1), Color.White);
				else
					for (int y = 0; y < 5; y++)
						for (int x = 0; x < 5; x++)
							if (icon[y][x] == '#')
								Rect(sb, new Rectangle(r.Center.X - 2 + x, r.Y + 2 + y, 1, 1), current ? Gold : Paper);
				if (Hover(r))
					tooltip = L("Filter" + name);
				if (Clicked(r) && !current) {
					effectFilter = cat;
					scroll[GlyphKind.Effect] = 0;
					SoundEngine.PlaySound(SoundID.MenuTick);
				}
			}
		}

		/// <summary>
		/// Up/down arrows to the right of the section label, if there is something to scroll. Returns the new first
		/// row.
		/// </summary>
		int ScrollArrows(SpriteBatch sb, BookLayout.Section sec, int first, int maxRow) {
			if (maxRow == 0)
				return first;
			int y = (int)sec.Label.Y;
			var up = new Rectangle(sec.RightEdge - 15, y, 7, 7);
			var down = new Rectangle(sec.RightEdge - 7, y, 7, 7);
			Arrow(sb, up, true, first > 0 ? (Hover(up) ? Gold : Ink) : InkFaint * 0.5f);
			Arrow(sb, down, false, first < maxRow ? (Hover(down) ? Gold : Ink) : InkFaint * 0.5f);
			if (Clicked(up) && first > 0) {
				SoundEngine.PlaySound(SoundID.MenuTick);
				return first - 1;
			}
			if (Clicked(down) && first < maxRow) {
				SoundEngine.PlaySound(SoundID.MenuTick);
				return first + 1;
			}
			return first;
		}

		/// <summary>
		/// Scroll bar to the right of the section grid, visible only when there are more glyphs than fit (few glyphs at
		/// low tiers: no bar). The slider is dragged with the mouse, a click on the track jumps there. Returns the new
		/// first row.
		/// </summary>
		int ScrollBar(SpriteBatch sb, GlyphKind kind, BookLayout.Section sec, int first, int maxRow, int rows) {
			if (maxRow == 0)
				return first;
			var grid = sec.GridBook;
			var track = new Rectangle(grid.Right + 2, grid.Y, 3, grid.Height - 2);
			int thumbH = System.Math.Max(6, track.Height * sec.Rows / rows);
			int thumbY = track.Y + (track.Height - thumbH) * first / maxRow;
			var grab = new Rectangle(track.X - 2, track.Y, track.Width + 4, track.Height);
			if (click && Hover(grab))
				draggingBar = kind;
			if (draggingBar == kind) {
				float t = (mouse.Y - track.Y - thumbH / 2f) / System.Math.Max(1, track.Height - thumbH);
				first = System.Math.Clamp((int)System.Math.Round(t * maxRow), 0, maxRow);
				thumbY = track.Y + (track.Height - thumbH) * first / maxRow;
			}
			Rect(sb, track, PaperShade);
			Border(sb, track, PaperEdge);
			var leather = TabLeatherFor(book.Tier);
			Rect(sb, new Rectangle(track.X, thumbY, track.Width, thumbH), draggingBar == kind || Hover(grab) ? leather.Light : leather.Main);
			return first;
		}

		/// <summary>A 7x4 art-pixel triangle.</summary>
		static void Arrow(SpriteBatch sb, Rectangle r, bool up, Color c) {
			for (int row = 0; row < 4; row++) {
				int w = up ? 1 + row * 2 : 7 - row * 2;
				Rect(sb, new Rectangle(r.X + (7 - w) / 2, r.Y + 1 + row, w, 1), c);
			}
		}

		/// <summary>
		/// Library order: learned glyphs first, tier by tier (I before II), inside a tier in the order they were learned
		/// (starters first), potions after the other glyphs; then the unlearned ones, potions last too of the book's tier and below in the registry order. A learned glyph
		/// above the book's tier is still listed (locked); an unlearned one above it is not.
		/// </summary>
		List<Glyph> LibraryOrder(IEnumerable<Glyph> all, SpellbookPlayer books, GlyphKnowledgePlayer knowledge) {
			var list = all.Select((g, i) => (g, i)).ToList();
			static int Potion(Glyph g) => g is EffectGlyph { IsPotion: true } ? 1 : 0;
			var known = list.Where(x => books.Knows(x.g))
				.OrderBy(x => Potion(x.g)).ThenBy(x => x.g.BookTier).ThenBy(x => knowledge.LearnIndex(x.g)).ThenBy(x => x.i).Select(x => x.g);
			var unknown = list.Where(x => !books.Knows(x.g) && x.g.BookTier <= book.Tier)
				.OrderBy(x => Potion(x.g)).ThenBy(x => x.g.BookTier).ThenBy(x => x.i).Select(x => x.g);
			return known.Concat(unknown).ToList();
		}

		/// <summary>Right click on a glyph: its page in the handbook.</summary>
		void OpenInHandbook(Glyph g) {
			if (scribe || !handbook.ShowGlyph(g))
				return;
			help = true;
			SoundEngine.PlaySound(SoundID.MenuTick);
		}

		static readonly string[] FreshShape = { "#", "#", "#", ".", "#" };

		/// <summary>A just learned glyph: a small gold "!" with a dark outline in the top right corner.</summary>
		static void FreshMark(SpriteBatch sb, Rectangle r) {
			int x = r.Right - 4, y = r.Y + 2;
			for (int pass = 0; pass < 2; pass++)
				for (int py = 0; py < 5; py++) {
					if (FreshShape[py][0] != '#')
						continue;
					if (pass == 0)
						Rect(sb, new Rectangle(x - 1, y + py - 1, 3, 3), LeatherDark);
					else
						Rect(sb, new Rectangle(x, y + py, 1, 1), new Color(255, 214, 90));
				}
		}

		// --- Chain at the bottom of the left page ---

		void DrawChain(SpriteBatch sb, SpellbookPlayer books, List<Glyph> chain, Spell spell) {
			int left = BookLayout.ChainLeft, right = BookLayout.ChainRight, lineY = BookLayout.ChainLineY;
			Rect(sb, new Rectangle(left - 1, lineY, right - left + 1, 1), PaperEdge);
			// the third chain row (tier V book: 11 slots, 12 with a Seal) takes the place of the mana line, so mana is
			// written over the "Chain" label on its line
			bool threeRows = book.Slots > 2 * BookLayout.ChainPerRow;
			if (!threeRows)
				Text(sb, L("Chain"), new Vector2(left + 2, lineY + 3), InkFaint);
			// no "N/11" slot counter: the slots are visible anyway, and it crowded the weight

			bool removed = false;
			Space(sb, BookLayout.Small);
			for (int i = 0; i < book.Slots; i++) {
				var r = BookLayout.ChainSlotS(i);
				if (i > 0 && i % BookLayout.ChainPerRow != 0) {
					// arrow of five pixels between slots
					int ax = r.X - 3, ay = r.Y + r.Height / 2 - 2;
					foreach (var (dx, dy) in new[] { (0, 0), (1, 1), (2, 2), (1, 3), (0, 4) })
						Rect(sb, new Rectangle(ax + dx, ay + dy, 1, 1), InkFaint);
				}
				if (i < chain.Count) {
					var g = chain[i];
					bool hover = HoverS(r);
					// a glyph that does nothing here is not forbidden but greyed
					bool idle = SpellRules.DoesNothing(chain, i);
					Slot(sb, r, g, idle ? SlotLook.Faded : hover ? SlotLook.Hover : SlotLook.Normal);
					bool idleDelay = g is FlowEffect { Postpones: true } && !CompiledSpell.DelayMatters(chain, i);
					if (idleDelay)
						Border(sb, new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), InkRed * 0.7f, 1);
					if (hover && g != null)
						tooltip = GlyphTooltip(g, SpellCheck.Fine, idle ? L("GlyphIdle") : idleDelay ? L("DelayIdle") : null);
					if (hover && rightClick && g != null)
						OpenInHandbook(g);
					if (hover && click && !removed) {
						spell.RemoveAt(i);
						removed = true;
						SoundEngine.PlaySound(SoundID.MenuTick);
					}
				}
				else {
					Slot(sb, r, null, SlotLook.Empty, i == 0 ? GlyphKind.Form : GlyphKind.Effect);
					if (i == chain.Count)
						TextIn(sb, "+", r, InkFaint * 0.8f);
				}
			}
			Space(sb, 1f);
			if (removed)
				return;

			// mana and, if the chain is broken, a red "!" with the reason in the tooltip. The game's mana icon +
			// "have/total", then a weight icon + weight (the word "Mana" did not fit next to the slot counter in the
			// third row)
			var compiled = books.Compile(page, book, out var check);
			int rawMana = SpellRules.ManaCost(chain);
			int manaCost = rawMana > 0 ? System.Math.Max(1, (int)System.Math.Round(rawMana * (1f - book.ManaDiscount))) : 0;
			var manaPos = threeRows ? new Vector2(left + 2, lineY + 3) : BookLayout.Mana.ToVector2();
			float endX = ManaLine(sb, manaPos, $"{manaCost}/{Main.LocalPlayer.statManaMax2}", L("ManaTip", manaCost, Main.LocalPlayer.statManaMax2));
			if (compiled != null) {
				int weight = compiled.WeightFor(book.FreeWeight);
				int slow = (int)System.Math.Round(CompiledSpell.SlowdownPerGlyph * 100 * compiled.SlowWeightFor(book.FreeWeight));
				endX = WeightLine(sb, new Vector2(endX + 6, manaPos.Y), weight.ToString(), L("WeightTip", weight, slow));
			}
			else if (spell.IsEmpty)   // an empty page is not built, but its weight is zero (else the weight icon vanished)
				endX = WeightLine(sb, new Vector2(endX + 6, manaPos.Y), "0", L("WeightTip", 0, 0));
			if (compiled == null && !spell.IsEmpty) {
				var warn = new Rectangle((int)(endX + 4), (int)manaPos.Y - 1, 10, 10);
				Text(sb, "!", new Vector2(warn.X + 1, warn.Y + 1), InkRed);
				var strip = new Rectangle(left - 1, lineY, right - left + 1, BookLayout.Mana.Y + 10 - lineY);
				if (Hover(warn) || Hover(strip) && tooltip == null)
					tooltip = Tinted(check.Text(), TipRed);
			}
		}

		// --- Strip: name and buttons ---

		void DrawBar(SpriteBatch sb, SpellbookPlayer books, Spell spell) {
			var nameBox = BookLayout.NameBox;
			if (BookArt.Get(Typing ? BookArt.NameFieldActive : BookArt.NameField) is { } nameArt) {
				sb.Draw(nameArt, nameBox, Color.White);
			}
			else {
				Rect(sb, nameBox, Typing ? Color.Lerp(Paper, Color.White, 0.3f) : PaperShade);
				Border(sb, nameBox, Typing ? Gold : PaperEdge);
			}
			// a long name (up to 30) is shrunk until it fits, not cut
			string shown = Typing ? nameDraft + (Main.GameUpdateCount / 30 % 2 == 0 ? "_" : " ") : spell.Name;
			bool placeholder = !Typing && shown.Length == 0;
			if (placeholder)
				shown = scribe ? L("ScrollUnnamed") : L("Unnamed", page + 1);
			TextFit(sb, shown, nameBox, placeholder ? InkFaint : Ink);
			if (click) {
				if (Hover(nameBox) && !Typing)
					StartTyping(spell);
				else if (!Hover(nameBox) && Typing)
					StopTyping();
			}

			var clear = BookLayout.ClearButton;
			Button(sb, clear, L("Clear"), Hover(clear), !spell.IsEmpty);
			if (Clicked(clear) && !spell.IsEmpty) {
				spell.Clear();
				SoundEngine.PlaySound(SoundID.Grab);
			}

			var select = BookLayout.SelectButton;
			if (scribe) {
				// "Inscribe xN": the draft has no errors and at least one scroll is affordable (carried out by Items)
				var price = SpellbookPlayer.PriceOf?.Invoke(Main.LocalPlayer, book.Tier);
				bool can = books.CompileScrollDraft(book, out _) != null && price is { Affordable: > 0 };
				Button(sb, select, L("Inscribe", scribeCount), Hover(select) && can, can);
				if (Clicked(select) && can) {
					StopTyping();
					books.InscribeRequest = (book, scribeCount);
				}
				return;
			}
			bool isActive = books.SelectedFor(book) == page;
			Button(sb, select, isActive ? L("Active") : L("MakeActive"), Hover(select) && !isActive, !isActive);
			if (Clicked(select) && !isActive) {
				books.Select(page, book);
				SoundEngine.PlaySound(SoundID.MenuTick);
			}
		}

		// --- Scribe mode: the right page is the scroll ---

		void DrawScroll(SpriteBatch sb, SpellbookPlayer books, List<Glyph> chain, Spell spell) {
			var limits = ChainLimits;
			// parchment: the ScrollSheet.png art or a stand-in drawn by code
			if (BookArt.Get(BookArt.ScrollSheet) is { } sheetArt) {
				sb.Draw(sheetArt, BookLayout.ScrollArt, Color.White);
			}
			else {
				var s = BookLayout.ScrollSheet;
				var roll = new Color(205, 180, 130);
				Rect(sb, s, new Color(230, 210, 160));
				Border(sb, s, PaperEdge);
				foreach (int y in new[] { s.Y - 4, s.Bottom - 2 }) {
					var r = new Rectangle(s.X - 4, y, s.Width + 8, 6);
					Rect(sb, r, roll);
					Border(sb, r, PaperEdge);
				}
			}

			// name at the top of the scroll; shrinks if long
			string name = spell.Name.Length > 0 ? spell.Name : L("ScrollUnnamed");
			TextFit(sb, name, BookLayout.ScrollName, spell.Name.Length > 0 ? Ink : InkFaint, center: true, pad: 2);
			var sheet = BookLayout.ScrollSheet;
			Rect(sb, new Rectangle(sheet.X + 8, BookLayout.ScrollChainLineY, sheet.Width - 16, 1), PaperEdge);
			string count = $"{chain.Count}/{limits.Slots}";
			TextFit(sb, count, new Rectangle(sheet.Right - 40, BookLayout.ScrollChainLineY + 1, 34, 6), InkFaint, pad: 0);

			// chain: 4 per row, as many as the scroll allows (book +4)
			bool removed = false;
			Space(sb, BookLayout.Small);
			for (int i = 0; i < limits.Slots; i++) {
				var r = BookLayout.ScrollChainSlotS(i);
				if (i > 0 && i % BookLayout.ScrollChainPerRow != 0) {
					int ax = r.X - 5, ay = r.Y + r.Height / 2 - 2;
					foreach (var (dx, dy) in new[] { (0, 0), (1, 1), (2, 2), (1, 3), (0, 4) })
						Rect(sb, new Rectangle(ax + dx, ay + dy, 1, 1), InkFaint);
				}
				if (i < chain.Count) {
					var g = chain[i];
					bool hover = HoverS(r);
					bool idle = SpellRules.DoesNothing(chain, i);
					Slot(sb, r, g, idle ? SlotLook.Faded : hover ? SlotLook.Hover : SlotLook.Normal);
					bool idleDelay = g is FlowEffect { Postpones: true } && !CompiledSpell.DelayMatters(chain, i);
					if (idleDelay)
						Border(sb, new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), InkRed * 0.7f, 1);
					if (hover && g != null)
						tooltip = GlyphTooltip(g, SpellCheck.Fine, idle ? L("GlyphIdle") : idleDelay ? L("DelayIdle") : null);
					if (hover && click && !removed) {
						spell.RemoveAt(i);
						removed = true;
						SoundEngine.PlaySound(SoundID.MenuTick);
					}
				}
				else {
					Slot(sb, r, null, SlotLook.Empty, i == 0 ? GlyphKind.Form : GlyphKind.Effect);
					if (i == chain.Count)
						TextIn(sb, "+", r, InkFaint * 0.8f);
				}
			}
			Space(sb, 1f);
			if (removed)
				return;

			// scroll weight and mana (mana is half after the tier discount; weight as for this tier's book)
			Rect(sb, new Rectangle(sheet.X + 8, BookLayout.ScrollInfoLineY, sheet.Width - 16, 1), PaperEdge);
			var compiled = books.CompileScrollDraft(book, out var check);
			var small = new Rectangle(0, 0, 90, 8);
			if (compiled != null) {
				int weight = compiled.WeightFor(book.FreeWeight);
				int slow = (int)System.Math.Round(CompiledSpell.SlowdownPerGlyph * 100 * compiled.SlowWeightFor(book.FreeWeight));
				int mana = compiled.ManaCost > 0
					? System.Math.Max(1, (int)System.Math.Round(compiled.ManaCost * (1f - book.ManaDiscount) * BookLimits.ScrollManaFactor))
					: 0;
				WeightLine(sb, BookLayout.ScrollWeight.ToVector2(), $"{weight} (+{slow}%)", L("WeightTip", weight, slow));
				ManaLine(sb, BookLayout.ScrollMana.ToVector2(), mana.ToString(), L("ScrollManaTip", mana));
			}
			else if (!spell.IsEmpty) {
				var warn = At(small, BookLayout.ScrollWeight);
				TextFit(sb, "! " + L("ScrollBroken"), warn, InkRed, pad: 0);
				if (Hover(new Rectangle(warn.X, warn.Y, warn.Width, 18)))
					tooltip = Tinted(check.Text(), TipRed);
			}

			// price: paper and the tier additive, "have/need for N scrolls"
			if (SpellbookPlayer.PriceOf?.Invoke(Main.LocalPlayer, book.Tier) is { } price) {
				scribeCount = System.Math.Clamp(scribeCount, 1, System.Math.Max(1, price.Affordable));
				PriceLine(sb, price.PaperType, price.PaperHave, scribeCount, BookLayout.ScrollPaper);
				PriceLine(sb, price.IngredientType, price.IngredientHave, price.IngredientNeed * scribeCount, BookLayout.ScrollIngredient);

				// how many scrolls: - N +, the wheel over the number, Shift for steps of 10. Small, so that "+10" and
				// "+100" fit on the right; RMB on them removes the same amount
				TextFit(sb, L("ScrollCount"), BookLayout.ScrollCountLabel, InkFaint, pad: 0);
				int step = Main.keyState.PressingShift() ? 10 : 1;
				int max = System.Math.Max(1, price.Affordable);
				var minus = BookLayout.ScrollMinus;
				var plus = BookLayout.ScrollPlus;
				var plus10 = BookLayout.ScrollPlus10;
				var plus100 = BookLayout.ScrollPlus100;
				Button(sb, minus, "-", Hover(minus) && scribeCount > 1, scribeCount > 1, pad: 1);
				Button(sb, plus, "+", Hover(plus) && scribeCount < max, scribeCount < max, pad: 1);
				Button(sb, plus10, "+10", Hover(plus10) && scribeCount < max, scribeCount < max, pad: 1);
				Button(sb, plus100, "+100", Hover(plus100) && scribeCount < max, scribeCount < max, pad: 1);
				TextFit(sb, scribeCount.ToString(), BookLayout.ScrollCountBox, Ink, center: true, pad: 1);
				if (Clicked(minus))
					scribeCount = System.Math.Max(1, scribeCount - step);
				if (Clicked(plus))
					scribeCount = System.Math.Min(max, scribeCount + step);
				foreach (var (button, amount) in new[] { (plus10, 10), (plus100, 100) }) {
					if (Clicked(button))
						scribeCount = System.Math.Min(max, scribeCount + amount);
					if (rightClick && Hover(button))
						scribeCount = System.Math.Max(1, scribeCount - amount);
				}
				var wheelArea = new Rectangle(minus.X, minus.Y, plus100.Right - minus.X, minus.Height);
				if (Hover(wheelArea) && PlayerInput.ScrollWheelDeltaForUI != 0) {
					scribeCount = System.Math.Clamp(scribeCount + System.Math.Sign(PlayerInput.ScrollWheelDeltaForUI) * step, 1, max);
					PlayerInput.ScrollWheelDeltaForUI = 0;
				}
				if (Hover(wheelArea))
					tooltip = Tinted(L("ScrollCountTip", price.Affordable), TipGrey);
			}
		}

		static Rectangle At(Rectangle size, Point p) => new(p.X, p.Y, size.Width, size.Height);

		// --- Mana and weight: icons ---

		/// <summary>
		/// Mana and weight icons are drawn in screen pixels like the game's interface (the mana star is the vanilla
		/// 30x32 frame with a 22x24 star inside), by a whole multiplier: about 1 with the book at x4, 2 on big screens.
		/// A book pixel is bigger.
		/// </summary>
		float IconPixel => System.Math.Max(1, (int)System.Math.Round(bookScale / 4f)) / bookScale;

		/// <summary>Icon layer at the start of a text line (centred on its height), snapped to screen pixels.</summary>
		void IconLayer(SpriteBatch sb, Texture2D tex, Vector2 lineAt, Vector2 offset, Vector2 boxSize, int artPixel = 1) {
			if (tex == null)
				return;
			float k = IconPixel;
			offset *= artPixel;
			var pos = new Vector2(lineAt.X, lineAt.Y + PixelFont.Height / 2f - boxSize.Y * k / 2f) + offset * k;
			pos = new Vector2(System.MathF.Round(pos.X * bookScale), System.MathF.Round(pos.Y * bookScale)) / bookScale;
			sb.Draw(tex, pos, null, Color.White, 0f, Vector2.Zero, k * artPixel, SpriteEffects.None, 0f);
		}

		/// <summary>Mana star (<c>Assets/UI/Book/Mana.png</c>, a redraw of the vanilla one) and text.</summary>
		float ManaLine(SpriteBatch sb, Vector2 at, string text, string tip) => IconLine(sb, "Mana", at, text, tip);

		/// <summary>Weight icon (<c>Assets/UI/Book/Weight.png</c>) and the weight text.</summary>
		float WeightLine(SpriteBatch sb, Vector2 at, string text, string tip) => IconLine(sb, "Weight", at, text, tip);

		/// <summary>
		/// An icon from <c>Assets/UI/Book</c> and text; a tooltip on hover; returns the right edge (book px). The art
		/// is 15x16, like the vanilla mana star in "fat" pixels: drawn with a 2x2 screen pixel, exactly the star's size
		/// in the game's interface (a multiplier of the width, so 30x32 works too).
		/// </summary>
		float IconLine(SpriteBatch sb, string name, Vector2 at, string text, string tip) {
			var tex = BookArt.Get(name);
			int artPixel = tex != null ? System.Math.Max(1, (int)System.Math.Round(30f / tex.Width)) : 2;
			var box = tex != null ? new Vector2(tex.Width, tex.Height) * artPixel : new Vector2(30, 32);
			IconLayer(sb, tex, at, Vector2.Zero, box, artPixel);
			return IconText(sb, at, box.X * IconPixel, text, tip);
		}

		float IconText(SpriteBatch sb, Vector2 at, float iconWidth, string text, string tip) {
			var textAt = new Vector2(at.X + iconWidth + 2f, at.Y);
			Text(sb, text, textAt, Ink);
			float end = textAt.X + Measure(text).X;
			if (tip != null && Hover(new Rectangle((int)at.X, (int)at.Y - 2, (int)(end - at.X) + 1, PixelFont.Height + 4)))
				tooltip = tip;
			return end;
		}

		/// <summary>Icon of a price item (fitted into 9x9) and "have/need"; red if not enough.</summary>
		void PriceLine(SpriteBatch sb, int itemType, int have, int need, Point at) {
			Main.instance.LoadItem(itemType);
			var tex = Terraria.GameContent.TextureAssets.Item[itemType].Value;
			var frame = Main.itemAnimations[itemType]?.GetFrame(tex) ?? tex.Frame();
			float k = System.Math.Min(9f / frame.Width, 9f / frame.Height);
			var size = new Vector2(frame.Width, frame.Height) * k;
			sb.Draw(tex, new Vector2(at.X + (9 - size.X) / 2f, at.Y + (9 - size.Y) / 2f), frame, Color.White, 0f, Vector2.Zero, k, SpriteEffects.None, 0f);
			var box = new Rectangle(at.X + 11, at.Y + 1, 34, 8);
			TextFit(sb, $"{have}/{need}", box, have >= need ? Ink : InkRed, pad: 0);
			if (Hover(new Rectangle(at.X, at.Y, 45, 10)))
				tooltip = Lang.GetItemNameValue(itemType);
		}

		// --- Name input ---

		void UpdateTyping() {
			PlayerInput.WritingText = true;
			Main.instance.HandleIME();
			string next = Main.GetInputText(nameDraft);
			if (next.Length > Spell.MaxNameLength)
				next = next[..Spell.MaxNameLength];
			nameDraft = next;
			if (KeyPressed(Keys.Enter) || KeyPressed(Keys.Escape))
				StopTyping();
		}
	}
}
