using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria.ModLoader;

namespace ArcaneSyntax.UI.Common
{
	/// <summary>
	/// Drawn parts of the book from <c>Assets/UI/Book/&lt;name&gt;.png</c>. Any part may be missing: <see cref="Get"/>
	/// then returns null and the code draws a stand-in, so art can be replaced one file at a time.
	/// </summary>
	public static class BookArt
	{
		public const string Spread = "Spread";

		/// <summary>
		/// Book spread of a tier: Spread_Tier&lt;N&gt; (leather in the cover colour, tools/bake_tier_items.py), else
		/// Spread.
		/// </summary>
		public static Texture2D SpreadFor(int tier) => Get("Spread_Tier" + tier) ?? Get(Spread);

		/// <summary>
		/// A spell wheel part of a tier (<c>Assets/UI/Wheel/&lt;name&gt;_Tier&lt;N&gt;.png</c>, else
		/// <c>&lt;name&gt;.png</c>).
		/// </summary>
		public static Texture2D WheelFor(string name, int tier) =>
			GetAt($"ArcaneSyntax/Assets/UI/Wheel/{name}_Tier{tier}") ?? GetAt("ArcaneSyntax/Assets/UI/Wheel/" + name);

		static readonly string[] BookNames = { "Novice", "Apprentice", "Mage", "Archmage", "GreatestWizard" };

		/// <summary>
		/// Icon of the tier's book item (for the left tab). An asset path, not a reference to the book class.
		/// </summary>
		public static Texture2D BookIcon(int tier) {
			int i = System.Math.Clamp(tier, 1, BookNames.Length) - 1;
			return GetAt($"ArcaneSyntax/Spellbooks/Tier{i + 1}/{BookNames[i]}Spellbook");
		}

		/// <summary>Icon of the tier's scroll (for the scribe tab).</summary>
		public static Texture2D ScrollIcon(int tier) => GetAt("ArcaneSyntax/Items/Scrolls/ScrollTier" + System.Math.Clamp(tier, 1, 5));

		public const string SlotEmpty = "Slot_Empty";
		public const string SlotHover = "Slot_Hover";

		/// <summary>Glyph slot background by tier (tier 1 paper, tier 2 iron...): <c>SlotBg_Tier&lt;N&gt;</c>.</summary>
		public static string SlotBackground(int tier) => "SlotBg_Tier" + tier;

		/// <summary>
		/// Slot rim in the glyph kind's colour over the tier background: <c>Rim_Form / Rim_Effect / Rim_Augment /
		/// Rim_Empty</c>.
		/// </summary>
		public const string RimForm = "Rim_Form";
		public const string RimEffect = "Rim_Effect";
		public const string RimAugment = "Rim_Augment";
		public const string Tab = "Tab";
		public const string TabHover = "Tab_Hover";
		public const string TabCurrent = "Tab_Current";
		public const string TabLocked = "Tab_Locked";
		public const string FilterTab = "FilterTab";
		public const string FilterTabCurrent = "FilterTab_Current";
		public const string Button = "Button";
		public const string ButtonHover = "Button_Hover";
		public const string ButtonDisabled = "Button_Disabled";
		public const string NameField = "NameField";
		public const string NameFieldActive = "NameField_Active";

		/// <summary>
		/// Scroll parchment on the right page in scribe mode (110x158, drawn in <c>BookLayout.ScrollArt</c>).
		/// </summary>
		public const string ScrollSheet = "ScrollSheet";

		static readonly Dictionary<string, Asset<Texture2D>> cache = new();

		public static Texture2D Get(string name) => GetAt("ArcaneSyntax/Assets/UI/Book/" + name);

		/// <summary>Book art in the leather of a tier (<c>&lt;name&gt;_Tier&lt;N&gt;.png</c>, tools/bake_tier_items.py), else the Novice one.</summary>
		public static Texture2D ForTier(string name, int tier) => (tier > 1 ? Get(name + "_Tier" + tier) : null) ?? Get(name);

		/// <summary>Any mod texture by full path (cached; null if the file is missing).</summary>
		public static Texture2D GetAt(string path) {
			if (!cache.TryGetValue(path, out var asset)) {
				asset = ModContent.HasAsset(path) ? ModContent.Request<Texture2D>(path, AssetRequestMode.ImmediateLoad) : null;
				cache[path] = asset;
			}
			return asset?.Value;
		}

		internal static void Unload() => cache.Clear();
	}
}
