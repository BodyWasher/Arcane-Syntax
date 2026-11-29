using System;
using ArcaneSyntax.Core.Net;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Status
{
	/// <summary>
	/// Greed: a creature hit by a spell with Greed is marked for 2 s. If it dies in that time, each Greed gives a 25%
	/// chance that its loot drops again (by the drop rules). Not on bosses (a double treasure bag would be cheating).
	/// The mark is synced to every client (SpellNet).
	/// </summary>
	public class GreedyNPC : GlobalNPC
	{
		public const float ChancePerGreed = 0.25f;
		public const int MarkTicks = 120;

		int greed;
		int timeLeft;
		static bool rolling;

		public override bool InstancePerEntity => true;

		public override void Load() => SpellNet.Register(nameof(GreedyNPC), r => {
			var npc = r.ReadNpc();
			int greed = r.ReadByte(), ticks = r.ReadInt32();
			if (npc != null)
				Mark(npc, greed, ticks);
		});

		public static void Mark(NPC npc, int greed, int ticks = MarkTicks) {
			if (npc.boss || npc.type == NPCID.TargetDummy)
				return;
			SpellNet.Send(nameof(GreedyNPC), w => {
				w.WriteNpc(npc);
				w.Write((byte)greed);
				w.Write(ticks);
			});
			var g = npc.GetGlobalNPC<GreedyNPC>();
			g.greed = Math.Max(g.greed, greed);
			g.timeLeft = System.Math.Max(g.timeLeft, ticks);
		}

		public override void PostAI(NPC npc) {
			if (timeLeft > 0 && --timeLeft == 0)
				greed = 0;
		}

		public override void OnKill(NPC npc) {
			if (greed <= 0 || rolling)
				return;
			float chance = ChancePerGreed * greed;
			greed = 0;
			if (Main.rand.NextFloat() >= chance)
				return;
			rolling = true;
			try {
				var player = Main.player[npc.lastInteraction >= 0 && npc.lastInteraction < Main.maxPlayers ? npc.lastInteraction : Main.myPlayer];
				Main.ItemDropSolver.TryDropping(new DropAttemptInfo {
					npc = npc,
					player = player,
					rng = Main.rand,
					IsExpertMode = Main.expertMode,
					IsMasterMode = Main.masterMode,
				});
			}
			finally {
				rolling = false;
			}
			for (int i = 0; i < 14; i++) {
				var d = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.GoldCoin, 0f, -2f, 0, default, 1.2f);
				d.noGravity = true;
			}
		}
	}
}
