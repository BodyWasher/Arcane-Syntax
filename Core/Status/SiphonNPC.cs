using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Status
{
	/// <summary>
	/// Siphon (like Spectre armor): the creature is marked for 3 s, and spell damage on it heals the most wounded
	/// nearby player (the caster too) by 10%. The heal flies as the vanilla healing spirit
	/// (<c>ProjectileID.SpiritHeal</c>), so it reaches other players; limited by the caster's leech pool. Dummies do
	/// not heal.
	/// </summary>
	public class SiphonNPC : GlobalNPC
	{
		public const float Share = 0.10f;
		public const int Cap = 7, CapPerAmplify = 2;   // cap per hit
		public const int MarkTicks = 180;
		public const float RangeTiles = 50f;

		int timeLeft;
		int power;   // Amplify count on the mark: +2 HP to the cap each

		public override bool InstancePerEntity => true;

		/// <summary>
		/// Mark for <paramref name="ticks"/> (default <see cref="MarkTicks"/>) with <paramref name="power"/> Amplifies.
		/// </summary>
		public static void Mark(NPC npc, int ticks = MarkTicks, int power = 0) {
			var m = npc.GetGlobalNPC<SiphonNPC>();
			m.power = System.Math.Max(m.timeLeft > 0 ? m.power : 0, power);
			m.timeLeft = System.Math.Max(m.timeLeft, ticks);
		}

		public override void PostAI(NPC npc) {
			if (timeLeft > 0)
				timeLeft--;
		}

		/// <summary>Called from <c>SpellCast.Strike</c> after every spell hit.</summary>
		public static void OnSpellDamage(Player caster, NPC npc, int damage) {
			if (caster.whoAmI != Main.myPlayer || npc.type == NPCID.TargetDummy || npc.GetGlobalNPC<SiphonNPC>().timeLeft <= 0)
				return;
			Player target = null;
			float worst = 1f;
			foreach (var p in Main.ActivePlayers) {
				if (p.dead || p.statLife >= p.statLifeMax2 || Microsoft.Xna.Framework.Vector2.Distance(p.Center, npc.Center) > RangeTiles * 16f)
					continue;
				float ratio = p.statLife / (float)p.statLifeMax2;
				if (ratio < worst) {
					worst = ratio;
					target = p;
				}
			}
			if (target == null)
				return;
			int heal = Math.Min((int)(damage * Share), Cap + CapPerAmplify * npc.GetGlobalNPC<SiphonNPC>().power);
			if (heal <= 0)
				return;
			heal = SpellLeech.Take(caster, heal);   // the spell leech pool, not vanilla's
			if (heal <= 0)
				return;
			// light flies from the target to the healed player, slow to fast
			Visuals.InkPixels.GatherTo(target, npc.Center, npc.width * 0.3f + 6f, Math.Clamp(heal * 2, 8, 30), 30, Visuals.InkStyle.Holy, new Microsoft.Xna.Framework.Color(245, 245, 255));
			Projectile.NewProjectile(caster.GetSource_FromThis(), npc.Center, Microsoft.Xna.Framework.Vector2.Zero, ProjectileID.SpiritHeal,
				0, 0f, caster.whoAmI, target.whoAmI, heal);
		}
	}
}
