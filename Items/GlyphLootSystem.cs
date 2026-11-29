using System.Collections.Generic;
using System.Linq;
using ArcaneSyntax.Core.Glyphs;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Items
{
	/// <summary>
	/// Glyph recipe groups and the loot of finds. Everything is driven by glyph data (<see
	/// cref="Glyph.AddRecipeGroups"/>, <see cref="Glyph.Loot"/>), no concrete glyphs here. Chests are filled only when
	/// a new world is generated; at most one find per chest.
	/// </summary>
	public class GlyphLootSystem : ModSystem
	{
		public override void AddRecipeGroups() {
			foreach (var g in GlyphRegistry.All)
				g.AddRecipeGroups();
		}

		static IEnumerable<(Glyph Glyph, int Item)> Finds() =>
			GlyphRegistry.All.Where(g => g.Source == GlyphSource.Found && g.Loot != null && GlyphItem.TypeOf.ContainsKey(g.FullName))
				.Select(g => (g, GlyphItem.TypeOf[g.FullName]));

		public override void PostWorldGen() {
			var chestFinds = Finds().Where(f => f.Glyph.Loot.ChestStyle >= 0 && f.Glyph.Loot.ChestChance > 0).ToList();
			if (chestFinds.Count == 0)
				return;
			for (int i = 0; i < Main.maxChests; i++) {
				var chest = Main.chest[i];
				if (chest == null)
					continue;
				var tile = Main.tile[chest.x, chest.y];
				if (!tile.HasTile || tile.TileType != TileID.Containers)
					continue;
				int style = tile.TileFrameX / 36;
				bool surface = chest.y < Main.worldSurface;
				var fits = chestFinds.Where(f => f.Glyph.Loot.ChestStyle == style && DepthFits(f.Glyph.Loot.Depth, surface))
					.OrderBy(_ => WorldGen.genRand.Next()).ToList();
				foreach (var f in fits) {
					if (WorldGen.genRand.NextFloat() >= f.Glyph.Loot.ChestChance)
						continue;
					int slot = System.Array.FindIndex(chest.item, it => it == null || it.IsAir);
					if (slot >= 0)
						chest.item[slot].SetDefaults(f.Item);
					break;
				}
			}
		}

		static bool DepthFits(LootDepth depth, bool surface) => depth switch {
			LootDepth.Surface => surface,
			LootDepth.Underground => !surface,
			_ => true,
		};

		/// <summary>Find drops from creatures.</summary>
		internal class Drops : GlobalNPC
		{
			public override void ModifyNPCLoot(NPC npc, NPCLoot npcLoot) {
				foreach (var (glyph, item) in Finds())
					if (glyph.Loot.Npcs.Contains(npc.type))
						npcLoot.Add(ItemDropRule.Common(item, glyph.Loot.NpcDropDenominator));
			}
		}
	}
}
