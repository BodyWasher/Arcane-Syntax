using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>
	/// Piggy Bank: on self summons a flying piggy bank (like the Money Trough) and opens it at once; casting again closes it. Craft: piggy bank + 10 gold.
	/// </summary>
	public class PiggyBankEffect : EffectGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 5;
		public override SpellTarget Targets => SpellTarget.Self;
		public override int PlaceholderIcon => ItemID.PiggyBank;
		public override Color InkColor => new(255, 170, 190);
		public override InkStyle InkStyle => InkStyle.Holy;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.PiggyBank);
			recipe.AddIngredient(ItemID.GoldCoin, 10);
		}

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI != Main.myPlayer)
				return;
			// remove this player's previous flying bank (closing it if open: a second cast closes)
			bool wasOpen = target.chest == -2;
			foreach (var p in Main.ActiveProjectiles)
				if (p.owner == target.whoAmI && p.type == ProjectileID.FlyingPiggyBank)
					p.Kill();
			if (wasOpen) {
				target.chest = -1;
				SoundEngine.PlaySound(SoundID.MenuClose);
				return;
			}
			// vanilla closes the bank (-2) if there is neither a bank tile nor a tracked flying bank nearby, so open it through the flying bank like the Money Trough
			int id = Projectile.NewProjectile(cast.Source, target.Center, Vector2.Zero, ProjectileID.FlyingPiggyBank, 0, 0f, target.whoAmI);
			target.piggyBankProjTracker.Set(Main.projectile[id]);
			target.chest = -2;
			target.chestX = (int)(target.Center.X / 16f);
			target.chestY = (int)(target.Center.Y / 16f);
			target.SetTalkNPC(-1);
			Main.npcChatText = "";
			Main.editChest = false;
			Main.playerInventory = true;
			SoundEngine.PlaySound(SoundID.Item59);
			Recipe.FindRecipes();
		}
	}
}
