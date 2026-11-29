using System.Collections.Generic;
using System.Linq;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Glyphs
{
	/// <summary>All loaded glyphs. Order: forms, effects, augments; within a kind by tier and class name.</summary>
	public static class GlyphRegistry
	{
		static readonly List<Glyph> all = new();
		static readonly Dictionary<string, Glyph> byName = new();

		public static IReadOnlyList<Glyph> All => all;

		internal static void Add(Glyph glyph) {
			all.Add(glyph);
			byName[glyph.FullName] = glyph;
			if (glyph.LegacyNames != null)
				foreach (var old in glyph.LegacyNames)
					byName[glyph.Mod.Name + "/" + old] = glyph;
		}

		/// <summary>Glyph by saved name (including a former one, see <see cref="Glyph.LegacyNames"/>), or null.</summary>
		public static Glyph Get(string fullName) => fullName != null && byName.TryGetValue(fullName, out var g) ? g : null;

		public static IEnumerable<Glyph> OfKind(GlyphKind kind) => all.Where(g => g.Kind == kind);

		internal static void Sort() {
			var sorted = all.OrderBy(g => g.Kind).ThenBy(g => g.Tier).ThenBy(g => g.Name).ToList();
			all.Clear();
			all.AddRange(sorted);
		}

		internal static void Clear() {
			all.Clear();
			byName.Clear();
		}
	}

	internal class GlyphRegistrySystem : ModSystem
	{
		public override void PostSetupContent() => GlyphRegistry.Sort();

		public override void Unload() => GlyphRegistry.Clear();
	}
}
