using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.Localization;

namespace ArcaneSyntax.Glyphs.Tier4.Effects
{
	/// <summary>30 x book power damage (3x Harm), but each trigger costs the caster 15 HP (once per cast, even with Spores and Split; repeats in the chain each pay). Can kill. Weight 2.</summary>
	public class BloodPriceEffect : StrikeEffect
	{
		public override bool PlainOnRapid => false;   // damage is paid in health, so it is not free on rapid hits
		public override int Tier => 4;
		public override int ManaCost => 2;
		public override int PlaceholderIcon => ItemID.LifeCrystal;
		public override Color InkColor => new(200, 20, 40);
		public override InkStyle InkStyle => InkStyle.Blood;
		public override int CastWeight => 2;

		public const int BaseDamage = 30;
		public const int LifeCost = 15;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.LifeCrystal);
			recipe.AddIngredient(ItemID.SoulofFright, 5);
		}

		protected override float Base => BaseDamage;
		protected override float Knockback => 4f;

		/// <summary>On a player (and on self): the price is paid the same way, once per cast.</summary>
		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (cast.FirstTime((this, stats.Repeat)))
				Pay(cast.Caster);
			base.OnPlayer(cast, target, stats);
		}

		protected override void StrikeCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			if (cast.FirstTime((this, stats.Repeat)))
				Pay(cast.Caster);
			base.StrikeCreature(cast, npc, stats);
			for (int i = 0; i < 8; i++)
				Dust.NewDust(npc.position, npc.width, npc.height, DustID.Blood, 0f, -1f, 0, default, 1.3f);
		}

		static void Pay(Player player) {
			if (player.whoAmI != Main.myPlayer)
				return;
			player.statLife -= LifeCost;
			CombatText.NewText(player.Hitbox, CombatText.DamagedFriendly, LifeCost);
			BloodPricePlayer.Pay(player);
			if (player.statLife <= 0) {
				player.statLife = 0;
				player.KillMe(PlayerDeathReason.ByCustomReason(NetworkText.FromKey("Mods.ArcaneSyntax.BloodPrice.Death", player.name)), LifeCost, 0);
			}
			else if (Main.netMode == NetmodeID.MultiplayerClient) {
				NetMessage.SendData(MessageID.PlayerLifeMana, -1, -1, null, player.whoAmI);
			}
		}
	}

	/// <summary>Payment visuals: a splash of blood pixels at the moment of payment, then the caster bleeds downward for a second with fewer and fewer drops. Own player only.</summary>
	public class BloodPricePlayer : Terraria.ModLoader.ModPlayer
	{
		const int BleedTicks = 60;
		static readonly Color Blood = new(200, 20, 35);
		int left;

		public override void Load() => Core.Net.SpellNet.Register(nameof(BloodPricePlayer), r => {
			int who = r.ReadByte();
			if (who >= Main.maxPlayers || !Main.player[who].active)
				return;
			Main.player[who].GetModPlayer<BloodPricePlayer>().left = BleedTicks;
			Core.Net.SpellNet.Send(nameof(BloodPricePlayer), w => w.Write((byte)who));   // the server passes it on
		});

		public static void Pay(Player player) {
			Core.Net.SpellNet.Send(nameof(BloodPricePlayer), w => w.Write((byte)player.whoAmI));   // the bleed afterwards; the splash is mirrored
			if (Main.dedServ)
				return;
			Core.Visuals.InkPixels.Burst(player.Center, 90, 7f, Core.Visuals.InkStyle.Blood, Blood, life: 38);
			for (int i = 0; i < 20; i++)
				Core.Visuals.InkSparks.Spawn(player.Center, Main.rand.NextVector2Circular(5f, 5f), Blood, Main.rand.NextFloat(1f, 1.4f), Core.Visuals.InkSparks.Motion.Burst);
			player.GetModPlayer<BloodPricePlayer>().left = BleedTicks;
		}

		public override void PostUpdate() {
			if (left <= 0 || Main.dedServ)
				return;
			float k = left-- / (float)BleedTicks;   // 1 to 0: fewer drops
			float n = 5f * k;
			for (int i = 0; i < (int)n + (Main.rand.NextFloat() < n % 1f ? 1 : 0); i++)
				Core.Visuals.InkPixels.Spawn(Player.position + new Vector2(Main.rand.NextFloat(Player.width), Main.rand.NextFloat(Player.height * 0.8f)),
					new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), Main.rand.NextFloat(0.3f, 1.4f)), Main.rand.Next(26, 40), Core.Visuals.InkStyle.Blood, Blood,
					Main.rand.NextBool(3) ? Core.Visuals.InkPixels.Kind.Crust : Core.Visuals.InkPixels.Kind.Flow);
		}
	}
}
