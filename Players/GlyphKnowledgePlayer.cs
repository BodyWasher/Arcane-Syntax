using System.Collections.Generic;
using System.Linq;
using ArcaneSyntax.Core.Glyphs;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneSyntax.Players
{
	/// <summary>
	/// Glyphs the character has learned: forever, per character, not per book. Starter glyphs (<see
	/// cref="GlyphSource.Starter"/>) are always known; the others are learned with a glyph item.
	/// </summary>
	public class GlyphKnowledgePlayer : ModPlayer
	{
		readonly HashSet<string> learned = new();
		readonly HashSet<string> favorites = new();

		/// <summary>Favourite glyphs (star in the book): first in their list.</summary>
		public bool IsFavorite(Glyph glyph) => glyph != null && favorites.Contains(glyph.FullName);

		public void ToggleFavorite(Glyph glyph) {
			if (glyph != null && !favorites.Remove(glyph.FullName))
				favorites.Add(glyph.FullName);
		}

		/// <summary>Grows on every learn (for spell caches).</summary>
		public int Version { get; private set; }

		public bool Knows(Glyph glyph) => glyph != null && (glyph.Source == GlyphSource.Starter || learned.Contains(glyph.FullName));

		public bool Learn(Glyph glyph) {
			if (glyph == null || !learned.Add(glyph.FullName))
				return false;
			Version++;
			return true;
		}

		public void Forget(Glyph glyph) {
			if (glyph != null && learned.Remove(glyph.FullName))
				Version++;
		}

		/// <summary>Map a glyph name from an old save to the current one (Delay is now an effect).</summary>
		static string Current(string name) => Core.Glyphs.GlyphRegistry.Get(name)?.FullName ?? name;

		public override void SaveData(TagCompound tag) {
			tag["learned"] = learned.ToList();
			tag["favorites"] = favorites.ToList();
		}

		public override void LoadData(TagCompound tag) {
			learned.Clear();
			foreach (var name in tag.GetList<string>("learned"))
				learned.Add(Current(name));
			favorites.Clear();
			foreach (var name in tag.GetList<string>("favorites"))
				favorites.Add(Current(name));
			Version++;
		}
	}
}
