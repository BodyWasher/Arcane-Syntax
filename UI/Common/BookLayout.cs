using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;

namespace ArcaneSyntax.UI.Common
{
	/// <summary>
	/// Book editor layout, the only source of coordinates. Everything is in ART PIXELS of a 288x204 canvas: the 268x180
	/// book in the top-left corner, bookmarks 1-10 sticking out on the right, a leather strip (name, buttons) at the
	/// bottom. On screen the canvas is scaled by a whole number (1080p: x4); text is the 8x8 pixel font. Part art is
	/// Assets/UI/Book/*.png, drawn on top 1:1.
	/// </summary>
	public static class BookLayout
	{
		public const int Width = 288;
		public const int Height = 204;

		// --- Background (Spread.png): book + strip ---
		public static readonly Rectangle Book = new(0, 0, 269, 180);   // the book in Spread.png (269x204 with the strip)
		public static readonly Rectangle LeftPage = new(8, 6, 118, 168);
		public static readonly Rectangle RightPage = new(142, 6, 118, 168);

		// --- Small scale: library and chain glyphs --- Glyphs are drawn at 3/4 of a book pixel: with the book at x4
		// (1080p) that is exactly 3 screen pixels per art pixel, so icons stay sharp. Coordinates below with the
		// suffix S are in these small units (book units = S x Small).
		public const float Small = 0.75f;

		// --- Library: forms and augments on the left (two scrollable sections), effects on the right ---
		public const int LibraryColumns = 5;
		public const int LibraryStepS = 24;   // slot 22 + gap 2

		/// <summary>
		/// A scrollable section: label (book px), top-left of the grid (in <see cref="Scale"/> units), visible rows,
		/// right edge for the arrows, columns, icon scale (fraction of a book pixel).
		/// </summary>
		public readonly record struct Section(Vector2 Label, Point GridS, int Rows, int RightEdge, int Columns = LibraryColumns, float Scale = Small)
		{
			/// <summary>Grid in book px (for the scroll bar).</summary>
			public Rectangle GridBook => new((int)(GridS.X * Scale), (int)(GridS.Y * Scale),
				(int)(Columns * LibraryStepS * Scale), (int)(Rows * LibraryStepS * Scale));
		}

		public static readonly Section Forms = new(new Vector2(15, 9), new Point(20, 24), 2, 121);
		public static readonly Section Augments = new(new Vector2(15, 55), new Point(20, 86), 2, 121);
		public static readonly Section Effects = new(new Vector2(150, 9), new Point(200, 24), 8, 255);

		public static Section SectionOf(GlyphKind kind, bool scribe = false) => kind switch {
			GlyphKind.Form => Forms,
			GlyphKind.Augment => Augments,
			_ => scribe ? ScribeEffects : Effects,
		};

		// --- Scribe mode: the whole library on the left page, forms and augments like in the book, effects smaller
		// (5/8 of a book pixel; there are many), the right page is the scroll itself ---
		public const float Tiny = 0.625f;
		public static readonly Section ScribeEffects = new(new Vector2(15, 102), new Point(24, 178), 4, 121, 6, Tiny);

		/// <summary>Scroll parchment on the right page (book px) and its parts.</summary>
		public static readonly Rectangle ScrollSheet = new(150, 14, 102, 150);
		/// <summary>
		/// Where the parchment art is drawn (Assets/UI/Book/ScrollSheet.png, 110x158: the sheet + rolls at the top and
		/// bottom).
		/// </summary>
		public static readonly Rectangle ScrollArt = new(146, 10, 110, 158);
		public static readonly Rectangle ScrollName = new(154, 17, 94, 13);
		public const int ScrollChainLineY = 32;
		public const int ScrollChainXS = 208;   // 156 in book px
		public const int ScrollChainTopS = 53;   // 40 in book px
		public const int ScrollChainPerRow = 4;
		public const int ScrollChainStepS = 29;
		public const int ScrollInfoLineY = 114;
		public static readonly Point ScrollWeight = new(158, 118);
		public static readonly Point ScrollMana = new(158, 127);
		public static readonly Point ScrollPaper = new(158, 136);
		public static readonly Point ScrollIngredient = new(203, 136);
		// scroll counter: small label, - N +, +10, +100
		public static readonly Rectangle ScrollCountLabel = new(158, 150, 24, 8);
		public static readonly Rectangle ScrollMinus = new(183, 149, 8, 10);
		public static readonly Rectangle ScrollCountBox = new(191, 149, 14, 10);
		public static readonly Rectangle ScrollPlus = new(205, 149, 8, 10);
		public static readonly Rectangle ScrollPlus10 = new(214, 149, 14, 10);
		public static readonly Rectangle ScrollPlus100 = new(229, 149, 17, 10);

		public static Rectangle ScrollChainSlotS(int i) =>
			new(ScrollChainXS + i % ScrollChainPerRow * ScrollChainStepS, ScrollChainTopS + i / ScrollChainPerRow * ChainRowStepS, SlotSize, SlotSize);

		// --- Chain at the bottom of the left page: 5 per row, rows go down (small units) ---
		public const int ChainXS = 20;
		public const int ChainTopS = 152;
		public const int ChainPerRow = 5;
		public const int ChainStepS = 26;   // slot 22 + 4 for the arrow
		public const int ChainRowStepS = 24;
		public const int ChainLineY = 102;   // line and the "Chain" label (book px)
		public const int ChainLeft = 15;
		public const int ChainRight = 118;
		public static readonly Point Mana = new(17, 160);

		public static Rectangle ChainSlotS(int i) =>
			new(ChainXS + i % ChainPerRow * ChainStepS, ChainTopS + i / ChainPerRow * ChainRowStepS, SlotSize, SlotSize);

		// --- Slots ---
		public const int SlotSize = 22;

		// --- Bookmarks 1-10 on the right (go under the cover) ---
		public static Rectangle Tab(int i) => new(264, 12 + i * 15, 24, 13);
		/// <summary>Effect filter tab <paramref name="i"/> sticking out above the right page.</summary>
		public static Rectangle FilterTab(int i) => new(152 + i * 20, -10, 19, 10);

		public static Rectangle TabLabel(int i) => new(268, 12 + i * 15, 18, 13);   // visible part of the bookmark

		// --- Mode tabs on the left (go under the cover): 0 spells, 1 handbook ---
		public static Rectangle ModeTab(int i) => new(-28, 12 + i * 17, 32, 15);
		public static Rectangle ModeTabLabel(int i) => new(-24, 12 + i * 17, 24, 15);   // visible part (the tab's centre is the icon's centre)
		public static readonly Rectangle ModeTabs = new(-28, 12, 32, 32);
		public static readonly Rectangle ModeTabsScribe = new(-28, 12, 32, 49);   // + the scroll tab

		// --- Bottom strip ---
		public static readonly Rectangle NameBox = new(8, 186, 103, 13);
		public static readonly Rectangle ClearButton = new(118, 186, 71, 13);
		public static readonly Rectangle SelectButton = new(190, 186, 71, 13);
	}
}
