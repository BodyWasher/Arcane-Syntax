using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Items.Forge;
using ArcaneSyntax.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneSyntax.Items.Scrolls
{
	/// <summary>
	/// Inscribing scrolls. The scribe editor (UI) puts a request in <see cref="SpellbookPlayer.InscribeRequest"/> and
	/// it is carried out here: needs a Scribe's Desk nearby, a draft without errors, paper and the tier additive.
	/// Inscribes as many as asked, up to what the player can pay.
	/// </summary>
	public class ScrollScribePlayer : ModPlayer
	{
		public override void Load() => SpellbookPlayer.PriceOf = Price;

		public override void Unload() => SpellbookPlayer.PriceOf = null;

		/// <summary>
		/// Price of a tier's scroll for the scribe window: paper and additive (icon: the first additive item).
		/// </summary>
		static SpellbookPlayer.ScrollPrice Price(Player player, int tier) {
			var (items, need) = ScrollCost.Ingredient(tier);
			return new(ModContent.ItemType<ScrollPaper>(), ScrollCost.Paper(player), items[0], ScrollCost.IngredientCount(player, tier),
				need, ScrollCost.Affordable(player, tier));
		}

		/// <summary>
		/// A Scribe's Desk is "nearby" if it is in the crafting station range (adjTile) or in the range from which it
		/// can be right-clicked. The right-click range is larger, and adjTile alone closed a window opened from a
		/// distance in the same frame.
		/// </summary>
		static bool NearDesk(Player player) {
			int type = ModContent.TileType<GlyphForgeTile>();
			if (player.adjTile[type])
				return true;
			int cx = (int)(player.Center.X / 16f), cy = (int)(player.Center.Y / 16f);
			for (int x = cx - 10; x <= cx + 10; x++)
				for (int y = cy - 9; y <= cy + 9; y++) {
					if (!WorldGen.InWorld(x, y, 2))
						continue;
					var tile = Main.tile[x, y];
					if (tile.HasTile && tile.TileType == type && player.IsInTileInteractionRange(x, y, Terraria.DataStructures.TileReachCheckSettings.Simple))
						return true;
				}
			return false;
		}

		public override void PostUpdate() {
			var books = Player.GetModPlayer<SpellbookPlayer>();
			books.NearScribeDesk = NearDesk(Player);
			if (books.InscribeRequest is not { } request)
				return;
			books.InscribeRequest = null;
			if (Player.whoAmI != Main.myPlayer)
				return;
			string L(string key, params object[] args) => Language.GetTextValue("Mods.ArcaneSyntax.Scroll." + key, args);
			void Say(string text, Color color) => CombatText.NewText(Player.Hitbox, color, text);

			if (!books.NearScribeDesk) {
				Say(L("NeedDesk"), new Color(230, 110, 90));
				return;
			}
			var book = request.Book;
			if (books.CompileScrollDraft(book, out var check) == null) {
				Say(check.Text(), new Color(230, 110, 90));
				return;
			}
			int count = System.Math.Min(request.Count, ScrollCost.Affordable(Player, book.Tier));
			if (count <= 0) {
				Say(L("NoMaterials"), new Color(230, 110, 90));
				return;
			}
			ScrollCost.Pay(Player, book.Tier, count);
			Give(Player, books.ScrollDraftOf(book.Tier), book.ForScroll, count);
			SoundEngine.PlaySound(SoundID.Item4, Player.Center);
			Say(L("Inscribed", count), new Color(255, 214, 140));
		}

		/// <summary>Give <paramref name="count"/> scrolls with this spell (no price: the caller charges it).</summary>
		public static void Give(Player player, Spell spell, BookLimits scroll, int count) {
			var item = new Item(SpellScroll.TypeFor(scroll.Tier));
			((SpellScroll)item.ModItem).Inscribe(spell, scroll);
			player.QuickSpawnItem(player.GetSource_Misc("ArcaneSyntax/Inscribe"), item, count);
		}
	}
}
