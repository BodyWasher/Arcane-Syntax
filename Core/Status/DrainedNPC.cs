using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Status
{
	/// <summary>
	/// Vampirism: for 3 s the creature is drained, and spell damage on it heals the caster 7.5% (like Vampire Knives),
	/// at most <see cref="Cap"/> HP per hit (+2 per Amplify), so one hit for thousands does not heal everything.
	/// Healing comes from the spell leech pool (<see cref="SpellLeech"/>: 30 HP, 12 HP/s). Dummies do not heal (as in
	/// vanilla).
	/// </summary>
	public class DrainedNPC : GlobalNPC
	{
		public const float Share = 0.075f;
		public const int Cap = 5, CapPerAmplify = 2;
		public const int MarkTicks = 180;

		int timeLeft;
		int power;   // Amplify count on the mark: +2 HP to the cap each

		public override bool InstancePerEntity => true;

		/// <summary>
		/// Mark for <paramref name="ticks"/> (default <see cref="MarkTicks"/>) with <paramref name="power"/> Amplifies.
		/// </summary>
		public static void Mark(NPC npc, int ticks = MarkTicks, int power = 0) {
			var m = npc.GetGlobalNPC<DrainedNPC>();
			m.power = System.Math.Max(m.timeLeft > 0 ? m.power : 0, power);
			m.timeLeft = System.Math.Max(m.timeLeft, ticks);
		}

		public override void PostAI(NPC npc) {
			if (timeLeft > 0)
				timeLeft--;
		}

		/// <summary>Called from <c>SpellCast.Strike</c> after every spell hit.</summary>
		public static void OnSpellDamage(Player player, NPC npc, int damage) {
			if (player.whoAmI != Main.myPlayer || npc.type == NPCID.TargetDummy || npc.GetGlobalNPC<DrainedNPC>().timeLeft <= 0)
				return;
			if (player.statLife >= player.statLifeMax2)
				return;
			// no "minimum 1 per hit" (else Stream and Shards would heal on every drop); capped per hit, limited by the
			// leech pool
			int heal = Math.Min((int)(damage * Share), Cap + CapPerAmplify * npc.GetGlobalNPC<DrainedNPC>().power);
			if (heal <= 0)
				return;
			heal = SpellLeech.Take(player, heal);
			if (heal <= 0)
				return;
			player.Heal(heal);
			// blood flies from the target to the caster, slow to fast
			Visuals.InkPixels.GatherTo(player, npc.Center, npc.width * 0.3f + 6f, Math.Clamp(heal * 2, 8, 30), 26, Visuals.InkStyle.Blood, new Microsoft.Xna.Framework.Color(220, 30, 45));
		}

		public override void DrawEffects(NPC npc, ref Microsoft.Xna.Framework.Color drawColor) {
			if (timeLeft > 0 && Main.rand.NextBool(6)) {
				var d = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Blood, 0f, -1f, 0, default, 1f);
				d.noGravity = true;
			}
		}
	}
}
