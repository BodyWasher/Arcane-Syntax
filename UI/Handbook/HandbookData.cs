using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Terraria.ModLoader;

namespace ArcaneSyntax.UI.Handbook
{
	/// <summary>
	/// A handbook page block: text, img, chain (a row of icons) or line. Blocks have no coordinates: the page lays them
	/// out in a column.
	/// </summary>
	public sealed class HbBlock
	{
		public string Type, Text = "", Color = "ink", Src;
		public float S = 1f;
		public bool Center, Attach, Plain;
		public int Gap = 7, W = 100;
		public string[] Items = System.Array.Empty<string>();
	}

	/// <summary>
	/// A page is a column of blocks: top-left (X, Y), width W, bottom Bottom, gap between blocks Gap and a tight gap
	/// Inner (for blocks with attach).
	/// </summary>
	public sealed class HbPage
	{
		public int X, Y, W, Bottom;
		public float Gap = 6f, Inner = 2.5f;
		public readonly List<HbBlock> Blocks = new();
	}

	public sealed class HbArrow
	{
		public bool Flip;
		public int X, Y;
	}

	/// <summary>
	/// A spread: two pages, tabs on the right (sections "Basics..." or "? I II III IV"), arrows. The key is as in the
	/// file (b1, rc2, Form_3_1, Effect_q2); the group (where the arrow flips) and the number inside it are derived from
	/// it.
	/// </summary>
	public sealed class HbSpread
	{
		public string Key, Group;
		public int Index;
		public readonly List<HbPage> Pages = new();
		public bool Back;
		public string[] Labels = System.Array.Empty<string>();
		public int Current, TabWidth = 24;
		public readonly List<HbArrow> Arrows = new();

		/// <summary>
		/// Basics and Recipes (section tabs) are the top level; the rest lies inside the Forms, Effects or Augments
		/// section.
		/// </summary>
		public bool IsTop => Group is "b" or "rc";

		/// <summary>The section inside ("Form", "Effect", "Augment") or null at the top level.</summary>
		public string Kind => IsTop ? null : Group[..Group.IndexOf('_')];
	}

	/// <summary>Handbook data from Assets/HandBook/HandBook.json (what the layout editor produced).</summary>
	public sealed class HandbookData
	{
		public readonly Dictionary<string, HbSpread> Spreads = new();
		readonly Dictionary<string, List<HbSpread>> groups = new();

		/// <summary>Spreads of a group in order (flipped with the arrows).</summary>
		public List<HbSpread> Group(string id) => groups.TryGetValue(id, out var g) ? g : null;

		static readonly Regex KeyRx = new(@"^(?:(?<top>b|rc)(?<n>\d+)|(?<kind>Form|Effect|Augment)_(?<tier>q|\d)(?:_?(?<m>\d+))?)$", RegexOptions.Compiled);

		const string Base = "Assets/HandBook/HandBook.json";

		/// <summary>
		/// Translation: HandBook.&lt;lang&gt;.json holds {"labels": {ru: translation}, "texts": {Russian block text:
		/// translation}}. The layout comes from the Russian file and only strings are replaced; a text without a
		/// translation stays Russian. Any non-Russian game language uses English.
		/// </summary>
		static string TranslationFor(string culture) => culture == "ru-RU" ? null : "Assets/HandBook/HandBook.en-US.json";

		public static HandbookData Load(string culture) {
			var data = new HandbookData();
			var mod = ModContent.GetInstance<global::ArcaneSyntax.ArcaneSyntax>();
			Dictionary<string, string> texts = null, labels = null;
			if (TranslationFor(culture) is { } path && mod.FileExists(path)) {
				using var tr = JsonDocument.Parse(mod.GetFileBytes(path));
				texts = Map(tr.RootElement, "texts");
				labels = Map(tr.RootElement, "labels");
			}
			using var doc = JsonDocument.Parse(mod.GetFileBytes(Base));
			foreach (var entry in doc.RootElement.EnumerateObject()) {
				var m = KeyRx.Match(entry.Name);
				if (!m.Success)
					continue;
				var sp = new HbSpread { Key = entry.Name };
				if (m.Groups["top"].Success) {
					sp.Group = m.Groups["top"].Value;
					sp.Index = int.Parse(m.Groups["n"].Value);
				}
				else {
					string tier = m.Groups["tier"].Value == "q" ? "0" : m.Groups["tier"].Value;
					sp.Group = m.Groups["kind"].Value + "_" + tier;
					sp.Index = m.Groups["m"].Success ? int.Parse(m.Groups["m"].Value) : 1;
				}
				foreach (var p in entry.Value.GetProperty("pages").EnumerateArray())
					sp.Pages.Add(ReadPage(p));
				foreach (var u in entry.Value.GetProperty("ui").EnumerateArray()) {
					switch (Str(u, "type")) {
						case "ltabs":
							sp.Back = Bool(u, "back");
							break;
						case "rtabs":
							sp.Current = (int)Num(u, "current");
							sp.TabWidth = (int)Num(u, "tw", 24);
							sp.Labels = u.GetProperty("labels").EnumerateArray().Select(e => e.GetString()).ToArray();
							break;
						case "arrow":
							sp.Arrows.Add(new HbArrow { Flip = Bool(u, "flip"), X = (int)Num(u, "x"), Y = (int)Num(u, "y") });
							break;
					}
				}
				data.Spreads[sp.Key] = sp;
				if (!data.groups.TryGetValue(sp.Group, out var list))
					data.groups[sp.Group] = list = new List<HbSpread>();
				list.Add(sp);
			}
			foreach (var list in data.groups.Values)
				list.Sort((a, b) => a.Index.CompareTo(b.Index));
			if (texts != null)
				foreach (var sp in data.Spreads.Values) {
					foreach (var page in sp.Pages)
						foreach (var block in page.Blocks)
							if (block.Type == "text" && texts.TryGetValue(block.Text, out var t))
								block.Text = t;
					sp.Labels = sp.Labels.Select(l => labels != null && labels.TryGetValue(l, out var t) ? t : l).ToArray();
				}
			return data;
		}

		static Dictionary<string, string> Map(JsonElement root, string name) {
			var map = new Dictionary<string, string>();
			if (root.TryGetProperty(name, out var obj) && obj.ValueKind == JsonValueKind.Object)
				foreach (var p in obj.EnumerateObject())
					if (p.Value.ValueKind == JsonValueKind.String)
						map[p.Name] = p.Value.GetString();
			return map;
		}

		static HbPage ReadPage(JsonElement e) {
			var page = new HbPage {
				X = (int)Num(e, "x"), Y = (int)Num(e, "y"), W = (int)Num(e, "w", 110), Bottom = (int)Num(e, "bottom", 172),
				Gap = Num(e, "gap", 6f), Inner = Num(e, "inner", 2.5f),
			};
			foreach (var b in e.GetProperty("blocks").EnumerateArray()) {
				var block = new HbBlock {
					Type = Str(b, "type"), Text = Str(b, "text"), Color = Str(b, "color", "ink"), Src = Str(b, "src"),
					S = Num(b, "s", 1f), Center = Bool(b, "center"), Attach = Bool(b, "attach"), Plain = Bool(b, "plain"),
					Gap = (int)Num(b, "gap", 7), W = (int)Num(b, "w", 100),
				};
				if (b.TryGetProperty("items", out var items))
					block.Items = items.EnumerateArray().Select(i => i.GetString()).ToArray();
				page.Blocks.Add(block);
			}
			return page;
		}

		static string Str(JsonElement e, string name, string def = "") =>
			e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : def;

		static float Num(JsonElement e, string name, float def = 0f) =>
			e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? (float)v.GetDouble() : def;

		static bool Bool(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
	}
}
