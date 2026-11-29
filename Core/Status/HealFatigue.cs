using System;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Status
{
	/// <summary>
	/// Soft healing fatigue: each spell heal of a player within <see cref="WindowTicks"/> of the previous one gives
	/// x<see cref="StepDown"/> of it, not below <see cref="Floor"/>; a longer pause resets it to 100%. The first heal
	/// of a fight is always full; spamming Heal III on the Archmage book settles near 10 HP/s. Stored on the target
	/// player, computed on the healer's client (in multiplayer each healer has their own fatigue).
	/// </summary>
	public class HealFatigue : ModPlayer
	{
		public const int WindowTicks = 90;
		public const float StepDown = 0.8f;
		public const float Floor = 0.5f;

		uint lastHeal;
		float factor = 1f;

		/// <summary>Multiplier for this heal; the next one in the window is weaker.</summary>
		public float Take() {
			uint now = Main.GameUpdateCount;
			if (now - lastHeal > WindowTicks)
				factor = 1f;
			float f = factor;
			factor = Math.Max(Floor, factor * StepDown);
			lastHeal = now;
			return f;
		}

		public static float Take(Player p) => p.GetModPlayer<HealFatigue>().Take();

		static readonly System.Collections.Generic.Dictionary<int, (uint last, float factor)> npcs = new();

		/// <summary>The same rule for a creature (by NPC slot, on the healer's client).</summary>
		public static float TakeNPC(NPC npc) {
			uint now = Main.GameUpdateCount;
			npcs.TryGetValue(npc.whoAmI, out var s);
			if (s.factor <= 0f || now - s.last > WindowTicks)
				s.factor = 1f;
			float f = s.factor;
			npcs[npc.whoAmI] = (now, Math.Max(Floor, s.factor * StepDown));
			return f;
		}

		internal class Cleanup : ModSystem
		{
			public override void OnWorldUnload() => npcs.Clear();
			public override void Unload() => npcs.Clear();
		}
	}
}
