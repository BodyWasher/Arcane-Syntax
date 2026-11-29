using System.Collections.Generic;
using ArcaneSyntax.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneSyntax.Items.BookSeals
{
	/// <summary>
	/// Book Seal, a boss trophy. Used like a Mana Crystal: permanently boosts the book of its tier on the character (+1
	/// chain slot, power x1.25) and is consumed. Novice: Eye of Cthulhu, Apprentice: Skeletron, Mage: the last
	/// mechanical boss, Archmage: Lunatic Cultist, Greatest Wizard: Moon Lord (drops in <see cref="BookSealDrops"/>).
	/// </summary>
	public abstract class BookSeal : ModItem
	{
		public abstract int Tier { get; }

		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

		public override void SetDefaults() {
			Item.width = 19;
			Item.height = 15;
			Item.maxStack = 9999;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 30;
			Item.useAnimation = 30;
			Item.consumable = true;
			Item.UseSound = SoundID.Item4;
			Item.rare = Tier switch { 1 => ItemRarityID.Blue, 2 => ItemRarityID.Orange, 3 => ItemRarityID.Pink, 4 => ItemRarityID.Yellow, _ => ItemRarityID.Red };
			Item.value = Item.sellPrice(gold: Tier * 2);
		}

		public override bool CanUseItem(Player player) => !player.GetModPlayer<BookSealPlayer>().Has(Tier);

		public override bool? UseItem(Player player) {
			if (player.whoAmI == Main.myPlayer && player.GetModPlayer<BookSealPlayer>().Apply(Tier))
				CombatText.NewText(player.Hitbox, new Color(255, 214, 140), Language.GetTextValue("Mods.ArcaneSyntax.BookSeal.Applied"));
			return true;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips) {
			bool done = Main.LocalPlayer.GetModPlayer<BookSealPlayer>().Has(Tier);
			string key = done ? "Mods.ArcaneSyntax.BookSeal.Known" : "Mods.ArcaneSyntax.BookSeal.Use";
			tooltips.Add(new TooltipLine(Mod, "SealUse", Language.GetTextValue(key)) { OverrideColor = done ? new Color(150, 150, 150) : new Color(140, 230, 120) });
		}
	}

	public class NoviceSeal : BookSeal
	{
		public override int Tier => 1;
	}

	public class ApprenticeSeal : BookSeal
	{
		public override int Tier => 2;
	}

	public class MageSeal : BookSeal
	{
		public override int Tier => 3;
	}

	public class ArchmageSeal : BookSeal
	{
		public override int Tier => 4;
	}

	public class GreatestWizardSeal : BookSeal
	{
		public override int Tier => 5;
	}
}
