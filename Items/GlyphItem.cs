using System.Collections.Generic;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Players;
using ArcaneSyntax.UI.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneSyntax.Items
{
	/// <summary>
	/// Glyph item: one per non-starter glyph (created in <see cref="GlyphItem.AddAll"/>). Used like a Mana Crystal: the
	/// character learns the glyph forever and the item is consumed; a learned glyph cannot be used. Crafted glyphs get
	/// a recipe from their essence (<see cref="Glyph.Essence"/>), finds drop only as loot. Drawn in the inventory like
	/// a glyph in the book: type-coloured frame + icon.
	/// </summary>
	[Autoload(false)]
	public class GlyphItem : ModItem
	{
		public Glyph Glyph { get; }

		public GlyphItem(Glyph glyph) => Glyph = glyph;

		public override string Name => "Glyph_" + Glyph.Name;

		protected override bool CloneNewInstances => true;

		/// <summary>
		/// Baked icon with a frame (<c>&lt;Class&gt;_Item.png</c>, made by the local tools/bake_glyph_items.py): seen
		/// by item search, the world, the cursor and other mods. Without it: the essence without a frame, then a
		/// vanilla placeholder.
		/// </summary>
		public override string Texture =>
			ModContent.HasAsset(Glyph.IconTexture + "_Item") ? Glyph.IconTexture + "_Item"
			: ModContent.HasAsset(Glyph.IconTexture) ? Glyph.IconTexture
			: $"Terraria/Images/Item_{(Glyph.PlaceholderIcon > 0 ? Glyph.PlaceholderIcon : ItemID.FallenStar)}";

		public override LocalizedText DisplayName => Language.GetText("Mods.ArcaneSyntax.GlyphItem.Name").WithFormatArgs(Glyph.DisplayName);

		public override LocalizedText Tooltip => LocalizedText.Empty;

		/// <summary>All glyph items by glyph name (FullName).</summary>
		public static readonly Dictionary<string, int> TypeOf = new();

		/// <summary>Create items for all non-starter glyphs. Called from Mod.Load, once the glyphs are loaded.</summary>
		public static void AddAll(Mod mod) {
			foreach (var g in GlyphRegistry.All)
				if (g.Source != GlyphSource.Starter)
					mod.AddContent(new GlyphItem(g));
		}

		public override void SetStaticDefaults() {
			TypeOf[Glyph.FullName] = Type;
			// old glyph item names (Glyph_DelayAugment) in chests and inventories map to the current items
			if (Glyph.LegacyNames != null)
				ModTypeLookup<ModItem>.RegisterLegacyNames(this, System.Array.ConvertAll(Glyph.LegacyNames, n => "Glyph_" + n));
			Item.ResearchUnlockCount = 1;
		}

		public override void SetDefaults() {
			Item.width = 22;
			Item.height = 22;
			Item.maxStack = 9999;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 30;
			Item.useAnimation = 30;
			Item.consumable = true;
			Item.UseSound = SoundID.Item4;
			Item.rare = Glyph.Source == GlyphSource.Found ? ItemRarityID.Orange : ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 20 * Glyph.Tier);
		}

		public override bool CanUseItem(Player player) => !player.GetModPlayer<GlyphKnowledgePlayer>().Knows(Glyph);

		public override bool? UseItem(Player player) {
			if (player.whoAmI == Main.myPlayer && player.GetModPlayer<GlyphKnowledgePlayer>().Learn(Glyph))
				CombatText.NewText(player.Hitbox, Glyph.InkColor, Language.GetTextValue("Mods.ArcaneSyntax.GlyphItem.Learned", Glyph.DisplayName.Value));
			return true;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips) {
			string L(string key, params object[] args) => Language.GetTextValue("Mods.ArcaneSyntax.GlyphItem." + key, args);
			string kind = Language.GetTextValue("Mods.ArcaneSyntax.Editor.Kind" + Glyph.Kind + "One");
			var metaColor = new Color(140, 185, 255);   // meta in soft blue like in the book; mana and weight in their own colours
			tooltips.Add(new TooltipLine(Mod, "GlyphMeta", BookStyle.MetaLine(L("Meta", kind, BookStyle.Roman(Glyph.Tier)), Glyph.ManaCost, Glyph.CastWeight, metaColor)));
			if (Glyph.Description.Value.Length > 0)
				tooltips.Add(new TooltipLine(Mod, "GlyphDesc", Glyph.Description.Value));
			bool known = Main.LocalPlayer.GetModPlayer<GlyphKnowledgePlayer>().Knows(Glyph);
			tooltips.Add(new TooltipLine(Mod, "GlyphUse", known ? L("Known") : L("Use")) { OverrideColor = known ? new Color(150, 150, 150) : new Color(140, 230, 120) });
		}

		/// <summary>In the inventory: like in the book, a type-coloured frame and an icon filling the slot.</summary>
		public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale) {
			int size = (int)(BookLayout.SlotSize * 1.4f * scale);
			var r = new Rectangle((int)position.X - size / 2, (int)position.Y - size / 2, size, size);
			BookStyle.Slot(spriteBatch, r, Glyph, BookStyle.SlotLook.Normal);
			return false;
		}

		public override void AddRecipes() {
			if (Glyph.Source != GlyphSource.Crafted)
				return;
			// Scribe's Desk: blank glyph of its tier + essence. If the tier has no blank glyph, essence only.
			var recipe = CreateRecipe();
			int blank = Forge.BlankGlyph.TypeFor(Glyph.Tier);
			if (blank > 0)
				recipe.AddIngredient(blank);
			Glyph.Essence(recipe);
			recipe.AddTile<Forge.GlyphForgeTile>();
			recipe.Register();
		}
	}
}
