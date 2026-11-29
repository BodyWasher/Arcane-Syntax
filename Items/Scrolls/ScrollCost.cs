using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Items.Scrolls
{
	/// <summary>
	/// Cost of one scroll: 1 paper + an additive of the tier of the book it is written with. I: 10 glowing mushrooms,
	/// II: a lens, III: a soul of light or night, IV: ectoplasm, V: any lunar fragment.
	/// </summary>
	public static class ScrollCost
	{
		public const int PaperPerScroll = 1;

		/// <summary>Additive items of a tier (any one of them) and how many a scroll needs.</summary>
		public static (int[] Items, int Count) Ingredient(int tier) => tier switch {
			<= 1 => (new int[] { ItemID.GlowingMushroom }, 10),
			2 => (new int[] { ItemID.Lens }, 1),
			3 => (new int[] { ItemID.SoulofLight, ItemID.SoulofNight }, 1),
			4 => (new int[] { ItemID.Ectoplasm }, 1),
			_ => (new int[] { ItemID.FragmentSolar, ItemID.FragmentVortex, ItemID.FragmentNebula, ItemID.FragmentStardust }, 1),
		};

		static int Count(Player player, int[] types) {
			int n = 0;
			foreach (var item in player.inventory)
				if (!item.IsAir && Array.IndexOf(types, item.type) >= 0)
					n += item.stack;
			return n;
		}

		public static int Paper(Player player) => Count(player, new[] { ModContent.ItemType<ScrollPaper>() });

		public static int IngredientCount(Player player, int tier) => Count(player, Ingredient(tier).Items);

		/// <summary>How many scrolls the player can pay for now.</summary>
		public static int Affordable(Player player, int tier) {
			var (_, need) = Ingredient(tier);
			return Math.Min(Paper(player) / PaperPerScroll, IngredientCount(player, tier) / need);
		}

		/// <summary>
		/// Charge the price of <paramref name="scrolls"/> scrolls (check <see cref="Affordable"/> first).
		/// </summary>
		public static void Pay(Player player, int tier, int scrolls) {
			Take(player, new[] { ModContent.ItemType<ScrollPaper>() }, PaperPerScroll * scrolls);
			var (items, need) = Ingredient(tier);
			Take(player, items, need * scrolls);
		}

		static void Take(Player player, int[] types, int amount) {
			foreach (var item in player.inventory) {
				if (amount <= 0)
					return;
				if (item.IsAir || Array.IndexOf(types, item.type) < 0)
					continue;
				int take = Math.Min(amount, item.stack);
				item.stack -= take;
				amount -= take;
				if (item.stack <= 0)
					item.TurnToAir();
			}
		}
	}
}
