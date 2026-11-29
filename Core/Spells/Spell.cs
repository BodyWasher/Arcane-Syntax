using System.Collections.Generic;
using System.Linq;
using ArcaneSyntax.Core.Glyphs;
using Terraria.ModLoader.IO;

namespace ArcaneSyntax.Core.Spells
{
	/// <summary>
	/// A spell as data: a name and a chain of glyph names. Validates nothing (see <see cref="SpellRules"/>).
	/// <see cref="Version"/> grows on every change (for caches).
	/// </summary>
	public sealed class Spell
	{
		/// <summary>Name of the spell and scroll (up to 30 characters; a long name is drawn smaller).</summary>
		public const int MaxNameLength = 30;

		readonly List<string> glyphs = new();
		string name = "";

		public string Name => name;
		public IReadOnlyList<string> Glyphs => glyphs;
		public int Version { get; private set; }
		public bool IsEmpty => glyphs.Count == 0;

		public void SetName(string value) {
			value ??= "";
			if (value.Length > MaxNameLength)
				value = value[..MaxNameLength];
			if (value == name)
				return;
			name = value;
			Version++;
		}

		public void Add(Glyph glyph) {
			glyphs.Add(glyph.FullName);
			Version++;
		}

		public void RemoveAt(int index) {
			if (index < 0 || index >= glyphs.Count)
				return;
			glyphs.RemoveAt(index);
			Version++;
		}

		public void Clear() {
			if (glyphs.Count == 0)
				return;
			glyphs.Clear();
			Version++;
		}

		public void SetGlyphs(IEnumerable<Glyph> chain) {
			glyphs.Clear();
			glyphs.AddRange(chain.Select(g => g.FullName));
			Version++;
		}

		/// <summary>Glyphs of the chain; glyphs removed from the mod come back as null.</summary>
		public List<Glyph> Resolve() => glyphs.Select(GlyphRegistry.Get).ToList();

		public TagCompound Save() => new() {
			["name"] = name,
			["glyphs"] = glyphs.ToList(),
		};

		public static Spell Load(TagCompound tag) {
			var spell = new Spell();
			spell.name = tag.GetString("name") ?? "";
			spell.glyphs.AddRange(tag.GetList<string>("glyphs"));
			return spell;
		}
	}
}
