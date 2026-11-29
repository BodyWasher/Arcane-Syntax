using System.Collections.Generic;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneSyntax.Players
{
	/// <summary>
	/// The character's spells and selected spell, a separate set per book tier (the Novice book does not show the Mage
	/// book's spells). Stored on the character, not the item, so losing or upgrading a book erases nothing. The book
	/// sets the tier, slots and number of available pages. A new tier's set starts with the starter spells (Spark,
	/// Pick).
	/// </summary>
	public class SpellbookPlayer : ModPlayer
	{
		public const int MaxPages = 10;

		/// <summary>Editor is open: the book does not cast. Set by UI.</summary>
		public bool EditorOpen { get; set; }

		/// <summary>The book asked to open the editor (RMB in the inventory). Taken by UI.</summary>
		public BookLimits? EditorRequest { get; set; }

		/// <summary>Book in hand on the previous tick (books report themselves), for UI keys.</summary>
		public BookLimits? HeldBook { get; private set; }

		/// <summary>Best book in the inventory on the previous tick.</summary>
		public BookLimits? BestBook { get; private set; }

		BookLimits? heldNow, bestNow;

		// ---- Scrolls. The scroll draft is a separate page per book tier, stored on the
		// character. The Scribe's Desk (RMB) asks to open the editor in scribe mode; the editor asks to inscribe N
		// scrolls, which Items carries out (ScrollScribePlayer): UI does not create items itself.

		/// <summary>The Scribe's Desk asked to open the editor in scribe mode for this book. Taken by UI.</summary>
		public BookLimits? ScribeRequest { get; set; }

		/// <summary>The scribe editor asked to inscribe the draft: book and count. Taken by Items.</summary>
		public (BookLimits Book, int Count)? InscribeRequest { get; set; }

		/// <summary>
		/// Price of a tier's scroll for the scribe window: what is spent and how much the player has. Filled by Items
		/// (UI does not reach into Items).
		/// </summary>
		public readonly record struct ScrollPrice(int PaperType, int PaperHave, int IngredientType, int IngredientHave, int IngredientNeed, int Affordable);

		/// <summary>The player's scroll price for this tier; set by Items on load.</summary>
		public static System.Func<Terraria.Player, int, ScrollPrice> PriceOf { get; set; }

		/// <summary>A Scribe's Desk is nearby (Items updates it every tick): without it the scribe window closes.</summary>
		public bool NearScribeDesk { get; set; }

		Dictionary<int, Spell> scrollDrafts = new();

		/// <summary>Scroll draft for this tier's book.</summary>
		public Spell ScrollDraftOf(int tier) {
			if (!scrollDrafts.TryGetValue(tier, out var spell)) {
				spell = new Spell();
				scrollDrafts[tier] = spell;
			}
			return spell;
		}

		/// <summary>Validate and build the scroll draft within this book's scroll limits.</summary>
		public CompiledSpell CompileScrollDraft(BookLimits book, out SpellCheck check) {
			var chain = ScrollDraftOf(book.Tier).Resolve();
			check = SpellRules.Check(chain, book.ForScroll, Knows, complete: true);
			return check.Ok ? CompiledSpell.From(chain) : null;
		}

		public void ReportHeld(BookLimits book) => heldNow = book;

		public void ReportOwned(BookLimits book) {
			if (bestNow == null || book.Tier > bestNow.Value.Tier)
				bestNow = book;
		}

		public override void PostUpdate() {
			HeldBook = heldNow;
			BestBook = bestNow ?? heldNow;
			heldNow = null;
			bestNow = null;
		}

		// Per book tier: pages, selected page, cache of built spells.
		Dictionary<int, Spell[]> pages = new();
		Dictionary<int, int> selected = new();
		readonly Dictionary<int, Cache[]> cache = new();

		struct Cache
		{
			public int SpellVersion, KnowledgeVersion, Slots;
			public bool Filled;
			public CompiledSpell Spell;
			public SpellCheck Check;
		}

		public override void Initialize() {
			pages = new Dictionary<int, Spell[]>();
			selected = new Dictionary<int, int>();
			scrollDrafts = new Dictionary<int, Spell>();
		}

		/// <summary>Spell pages of this tier's book (created on first access with the starter spells).</summary>
		public Spell[] PagesOf(BookLimits book) => PagesOf(book.Tier);

		public Spell[] PagesOf(int tier) {
			if (!pages.TryGetValue(tier, out var list)) {
				list = NewPages();
				pages[tier] = list;
			}
			return list;
		}

		static Spell[] NewPages() {
			var list = new Spell[MaxPages];
			for (int i = 0; i < MaxPages; i++)
				list[i] = new Spell();
			Starter(list[0], "Mods.ArcaneSyntax.Starter.Spark", "ArcaneSyntax/ProjectileForm", "ArcaneSyntax/HarmEffect");
			Starter(list[1], "Mods.ArcaneSyntax.Starter.Pick", "ArcaneSyntax/TouchForm", "ArcaneSyntax/DigEffect");
			return list;
		}

		static void Starter(Spell spell, string nameKey, params string[] glyphs) {
			var chain = new List<Glyph>();
			foreach (var name in glyphs) {
				var g = GlyphRegistry.Get(name);
				if (g == null)
					return;
				chain.Add(g);
			}
			spell.SetGlyphs(chain);
			spell.SetName(Terraria.Localization.Language.GetTextValue(nameKey));
		}

		Cache[] CacheOf(int tier) {
			if (!cache.TryGetValue(tier, out var c)) {
				c = new Cache[MaxPages];
				cache[tier] = c;
			}
			return c;
		}

		public void Select(int page, BookLimits book) => selected[book.Tier] = System.Math.Clamp(page, 0, System.Math.Max(0, book.Pages - 1));

		public int SelectedFor(BookLimits book) =>
			System.Math.Clamp(selected.TryGetValue(book.Tier, out int s) ? s : 0, 0, System.Math.Max(0, book.Pages - 1));

		public bool Knows(Glyph glyph) => Player.GetModPlayer<GlyphKnowledgePlayer>().Knows(glyph);

		/// <summary>Validate and build a page's spell for this book. Cached until changed.</summary>
		public CompiledSpell Compile(int page, BookLimits book, out SpellCheck check) {
			var knowledge = Player.GetModPlayer<GlyphKnowledgePlayer>();
			var spell = PagesOf(book)[page];
			ref var c = ref CacheOf(book.Tier)[page];
			if (!c.Filled || c.SpellVersion != spell.Version || c.KnowledgeVersion != knowledge.Version || c.Slots != book.Slots) {
				var chain = spell.Resolve();
				c.Check = SpellRules.Check(chain, book, knowledge.Knows, complete: true);
				c.Spell = c.Check.Ok ? CompiledSpell.From(chain) : null;
				c.SpellVersion = spell.Version;
				c.KnowledgeVersion = knowledge.Version;
				c.Slots = book.Slots;
				c.Filled = true;
			}
			check = c.Check;
			return c.Spell;
		}

		public override void SaveData(TagCompound tag) {
			var tiers = new List<TagCompound>();
			foreach (var (tier, list) in pages) {
				var saved = new List<TagCompound>();
				foreach (var p in list)
					saved.Add(p.Save());
				tiers.Add(new TagCompound {
					["tier"] = tier,
					["pages"] = saved,
					["selected"] = selected.TryGetValue(tier, out int s) ? s : 0,
				});
			}
			tag["books"] = tiers;
			var drafts = new List<TagCompound>();
			foreach (var (tier, spell) in scrollDrafts)
				if (!spell.IsEmpty || spell.Name.Length > 0)
					drafts.Add(new TagCompound { ["tier"] = tier, ["spell"] = spell.Save() });
			tag["scrollDrafts"] = drafts;
		}

		public override void LoadData(TagCompound tag) {
			pages = new Dictionary<int, Spell[]>();
			selected = new Dictionary<int, int>();
			scrollDrafts = new Dictionary<int, Spell>();
			cache.Clear();
			foreach (var d in tag.GetList<TagCompound>("scrollDrafts"))
				scrollDrafts[d.GetInt("tier")] = Spell.Load(d.GetCompound("spell"));
			if (tag.ContainsKey("books")) {
				foreach (var t in tag.GetList<TagCompound>("books")) {
					int tier = t.GetInt("tier");
					pages[tier] = LoadPages(t.GetList<TagCompound>("pages"));
					selected[tier] = t.GetInt("selected");
				}
			}
			else if (tag.ContainsKey("pages")) {
				// old save: one set for all books becomes the Novice book's set
				pages[1] = LoadPages(tag.GetList<TagCompound>("pages"));
				selected[1] = tag.GetInt("selected");
			}
		}

		static Spell[] LoadPages(IList<TagCompound> list) {
			var result = new Spell[MaxPages];
			for (int i = 0; i < MaxPages; i++)
				result[i] = i < list.Count ? Spell.Load(list[i]) : new Spell();
			return result;
		}
	}
}
