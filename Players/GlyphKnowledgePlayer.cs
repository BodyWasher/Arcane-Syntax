using System.Collections.Generic;
using System.Linq;
using ArcaneSyntax.Core.Glyphs;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneSyntax.Players
{
	/// <summary>
	/// Glyphs the character has learned: forever, per character, not per book. Starter glyphs (<see
	/// cref="GlyphSource.Starter"/>) are always known; the others are learned with a glyph item. Keeps the order they were
	/// learned in (the book library lists them so) and which ones the player has not looked at yet ("!").
	/// </summary>
	public class GlyphKnowledgePlayer : ModPlayer
	{
		readonly HashSet<string> learned = new();
		readonly List<string> order = new();
		readonly HashSet<string> fresh = new();

		/// <summary>Grows on every learn (for spell caches).</summary>
		public int Version { get; private set; }

		public bool Knows(Glyph glyph) => glyph != null && (glyph.Source == GlyphSource.Starter || learned.Contains(glyph.FullName));

		/// <summary>Place in the learning order: starters first (by registry order), then learned ones as learned.</summary>
		public int LearnIndex(Glyph glyph) {
			if (glyph == null)
				return int.MaxValue;
			if (glyph.Source == GlyphSource.Starter)
				return -1;
			int i = order.IndexOf(glyph.FullName);
			return i < 0 ? int.MaxValue : i;
		}

		/// <summary>Learned, but the player has not hovered it in the book yet.</summary>
		public bool IsFresh(Glyph glyph) => glyph != null && fresh.Contains(glyph.FullName);

		public bool AnyFresh => fresh.Count > 0;

		public void Seen(Glyph glyph) {
			if (glyph != null)
				fresh.Remove(glyph.FullName);
		}

		public bool Learn(Glyph glyph, bool markFresh = true) {
			if (glyph == null || !learned.Add(glyph.FullName))
				return false;
			order.Remove(glyph.FullName);
			order.Add(glyph.FullName);
			if (markFresh && glyph.Source != GlyphSource.Starter)
				fresh.Add(glyph.FullName);
			Version++;
			return true;
		}

		public void Forget(Glyph glyph) {
			if (glyph != null && learned.Remove(glyph.FullName)) {
				order.Remove(glyph.FullName);
				fresh.Remove(glyph.FullName);
				Version++;
			}
		}

		/// <summary>Map a glyph name from an old save to the current one (Delay is now an effect).</summary>
		static string Current(string name) => GlyphRegistry.Get(name)?.FullName ?? name;

		public override void SaveData(TagCompound tag) {
			tag["learned"] = order.Where(learned.Contains).ToList();
			tag["fresh"] = fresh.ToList();
		}

		public override void LoadData(TagCompound tag) {
			learned.Clear();
			order.Clear();
			fresh.Clear();
			// saves before the learning order kept a set: their order is whatever was stored, which is fine
			foreach (var name in tag.GetList<string>("learned")) {
				string n = Current(name);
				if (learned.Add(n))
					order.Add(n);
			}
			foreach (var name in tag.GetList<string>("fresh"))
				if (learned.Contains(Current(name)))
					fresh.Add(Current(name));
			Version++;
		}
	}
}
