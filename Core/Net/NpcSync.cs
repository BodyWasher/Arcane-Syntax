using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Net
{
	/// <summary>
	/// Direct NPC changes from a spell (a client cannot change an NPC: the server owns it and overwrites it). The caster
	/// applies at once for a smooth look, the server applies and re-sends the NPC to everyone.
	/// </summary>
	public static class NpcSync
	{
		/// <summary>Put the NPC at <paramref name="position"/> (top-left) and stop it (Swap).</summary>
		public static void Place(NPC npc, Vector2 position) {
			SpellNet.Send(nameof(Place), w => {
				w.WriteNpc(npc);
				w.WriteVector(position);
			});
			npc.position = position;
			npc.velocity = Vector2.Zero;
			Settle(npc);
		}

		/// <summary>Heal the NPC by <paramref name="amount"/> and show the green number on every client.</summary>
		public static void Heal(NPC npc, int amount) {
			SpellNet.Send(nameof(Heal), w => {
				w.WriteNpc(npc);
				w.Write(amount);
			});
			npc.life = System.Math.Min(npc.lifeMax, npc.life + amount);
			npc.HealEffect(amount, broadcast: false);
			Settle(npc);
		}

		static void Settle(NPC npc) {
			if (Main.netMode == NetmodeID.Server)
				npc.netUpdate = true;
		}

		internal class NpcSyncSystem : ModSystem
		{
			public override void Load() {
				SpellNet.Register(nameof(Place), r => {
					var npc = r.ReadNpc();
					var at = r.ReadVector();
					if (npc != null)
						Place(npc, at);
				});
				SpellNet.Register(nameof(Heal), r => {
					var npc = r.ReadNpc();
					int amount = r.ReadInt32();
					if (npc != null)
						Heal(npc, amount);
				});
			}
		}
	}
}
