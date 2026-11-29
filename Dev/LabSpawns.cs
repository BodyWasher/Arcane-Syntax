using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Dev
{
	/// <summary>
	/// Lab only: <c>/as nospawn</c> stops natural mob spawns (and removes the hostile ones already around) so only the
	/// creatures made with <c>/as mob</c> / <c>/as dummy</c> are there. Spawning is done by the server in multiplayer, so
	/// the switch lives there; a client sends it. Not saved: off after a restart.
	/// </summary>
	public class LabSpawns : GlobalNPC
	{
		public static bool Off;

		public override void Load() => Core.Net.SpellNet.Register(nameof(LabSpawns), r => {
			bool off = r.ReadBoolean();
			if (LabConfig.Enabled)
				Set(off);
		});

		public static void Set(bool off) {
			Core.Net.SpellNet.Send(nameof(LabSpawns), w => w.Write(off));
			Off = off;
			if (!off || Main.netMode == NetmodeID.MultiplayerClient)
				return;
			foreach (var npc in Main.ActiveNPCs)
				if (!npc.friendly && !npc.townNPC && npc.type != NPCID.TargetDummy && !npc.boss) {
					npc.active = false;
					if (Main.netMode == NetmodeID.Server)
						NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, npc.whoAmI);
				}
		}

		public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns) {
			if (Off)
				maxSpawns = 0;
		}

		internal class Reset : ModSystem
		{
			public override void OnWorldUnload() => Off = false;
		}
	}
}
