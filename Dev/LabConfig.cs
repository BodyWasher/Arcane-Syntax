using System.ComponentModel;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace ArcaneSyntax.Dev
{
	/// <summary>
	/// The developer lab commands (/as ...) are off unless this is on. Server side: in multiplayer the host decides,
	/// and the server checks it again for what it does on a client's request (spawning, natural spawns), so a client
	/// cannot cheat past it. The local lab tool (tools/lab.py, not in the repo) writes this config switched on into the
	/// lab's save folders.
	/// </summary>
	public class LabConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ServerSide;

		[DefaultValue(false)]
		public bool LabCommands;

		public static bool Enabled => ModContent.GetInstance<LabConfig>()?.LabCommands ?? false;
	}
}
