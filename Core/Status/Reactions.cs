using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;

namespace ArcaneSyntax.Core.Status
{
	/// <summary>
	/// Reactions to states: an effect on a creature in a certain vanilla state works differently. Small rules that combine on their own:
	/// <list type="bullet">
	/// <item><b>Freeze</b> - Chill on a wet creature: it stands still 1.5 s (a boss is slowed by half), the wetness goes.</item>
	/// <item><b>Shatter</b> - a hit on a held creature (Snare, Freeze): +50% damage, the hold ends.</item>
	/// <item><b>Steam</b> - Ignite on a wet creature: it does not burn but bursts into steam hitting everyone around, the wetness goes.</item>
	/// <item><b>Conductor</b> - Lightning on a wet creature: the discharge hits twice as hard.</item>
	/// <item><b>Poisoned Blood</b> - Poison on a bleeding creature: the poison works twice as fast.</item>
	/// </list>
	/// Each is visible: a label above the creature, sparks and a sound. Creatures only; the caster's cast decides them.
	/// </summary>
	public static class Reactions
	{
		public const int FreezeTicks = 90;
		public const float ShatterBonus = 1.5f;
		public const float SteamTiles = 3f;
		public const float ConductBonus = 2f;
		public const int ToxicTempo = 2;

		public static bool IsWet(NPC npc) => npc.HasBuff(BuffID.Wet) || npc.wet;

		public static void Dry(NPC npc) {
			int i = npc.FindBuffIndex(BuffID.Wet);
			if (i >= 0)
				npc.DelBuff(i);
		}

		/// <summary>Show a reaction: the name over the creature, sparks in the reaction's colour, a sound.</summary>
		public static void Show(NPC npc, string key, Color color, SoundStyle sound) {
			CombatText.NewText(npc.Hitbox, color, Language.GetTextValue("Mods.ArcaneSyntax.Reactions." + key), dramatic: true);
			for (int i = 0; i < 16; i++) {
				Core.Visuals.InkSparks.Spawn(npc.Center, Main.rand.NextVector2Circular(4f, 4f), color, 1.3f, Core.Visuals.InkSparks.Motion.Float);
			}
			SoundEngine.PlaySound(sound with { MaxInstances = 3 }, npc.Center);
		}
	}
}
