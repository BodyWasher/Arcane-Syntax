using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneSyntax.Items.BookSeals
{
	/// <summary>
	/// Where Seals drop. Normal mode: from the boss itself; Expert and Master: from the treasure bag. The Mage Seal
	/// comes from the mechanical boss after which all three are defeated (from the Twins, when the second dies).
	/// </summary>
	public class BookSealDrops : GlobalNPC
	{
		public override void ModifyNPCLoot(NPC npc, NPCLoot npcLoot) {
			switch (npc.type) {
				case NPCID.EyeofCthulhu:
					npcLoot.Add(ItemDropRule.ByCondition(new Conditions.NotExpert(), ModContent.ItemType<NoviceSeal>()));
					break;
				case NPCID.SkeletronHead:
					npcLoot.Add(ItemDropRule.ByCondition(new Conditions.NotExpert(), ModContent.ItemType<ApprenticeSeal>()));
					break;
				case NPCID.CultistBoss:
					// the Cultist has no treasure bag: the Seal drops from it in every mode
					npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<ArchmageSeal>()));
					break;
				case NPCID.MoonLordCore:
					npcLoot.Add(ItemDropRule.ByCondition(new Conditions.NotExpert(), ModContent.ItemType<GreatestWizardSeal>()));
					break;
				case NPCID.TheDestroyer:
				case NPCID.Retinazer:
				case NPCID.Spazmatism:
				case NPCID.SkeletronPrime:
					npcLoot.Add(ItemDropRule.ByCondition(new LastMechBoss(), ModContent.ItemType<MageSeal>()));
					break;
			}
		}

		/// <summary>
		/// Normal mode, and this mechanical boss is the last of the three (for the Twins, the last of two eyes).
		/// </summary>
		class LastMechBoss : IItemDropRuleCondition
		{
			public bool CanDrop(DropAttemptInfo info) {
				if (info.IsExpertMode || info.npc == null)
					return false;
				return info.npc.type switch {
					NPCID.TheDestroyer => NPC.downedMechBoss2 && NPC.downedMechBoss3,
					NPCID.Retinazer => !NPC.AnyNPCs(NPCID.Spazmatism) && NPC.downedMechBoss1 && NPC.downedMechBoss3,
					NPCID.Spazmatism => !NPC.AnyNPCs(NPCID.Retinazer) && NPC.downedMechBoss1 && NPC.downedMechBoss3,
					NPCID.SkeletronPrime => NPC.downedMechBoss1 && NPC.downedMechBoss2,
					_ => false,
				};
			}

			public bool CanShowItemDropInUI() => true;

			public string GetConditionDescription() => Language.GetTextValue("Mods.ArcaneSyntax.BookSeal.LastMechCondition");
		}
	}

	/// <summary>Seals in treasure bags (Expert and Master).</summary>
	public class BookSealBags : GlobalItem
	{
		public override void ModifyItemLoot(Item item, ItemLoot itemLoot) {
			switch (item.type) {
				case ItemID.EyeOfCthulhuBossBag:
					itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<NoviceSeal>()));
					break;
				case ItemID.SkeletronBossBag:
					itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<ApprenticeSeal>()));
					break;
				case ItemID.MoonLordBossBag:
					itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<GreatestWizardSeal>()));
					break;
				case ItemID.DestroyerBossBag:
				case ItemID.TwinsBossBag:
				case ItemID.SkeletronPrimeBossBag:
					itemLoot.Add(ItemDropRule.ByCondition(new AllMechsDown(), ModContent.ItemType<MageSeal>()));
					break;
			}
		}

		/// <summary>The bag is opened when all three mechanical bosses are already defeated.</summary>
		class AllMechsDown : IItemDropRuleCondition
		{
			public bool CanDrop(DropAttemptInfo info) => NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3;

			public bool CanShowItemDropInUI() => true;

			public string GetConditionDescription() => Language.GetTextValue("Mods.ArcaneSyntax.BookSeal.LastMechCondition");
		}
	}
}
