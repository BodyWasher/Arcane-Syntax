using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Core.Status
{
	/// <summary>
	/// A buff or debuff on a player from a spell: on yourself directly, on another player by the vanilla net message.
	/// </summary>
	public static class PlayerBuffs
	{
		public static void Give(Player target, int buff, int ticks) {
			if (target.whoAmI == Main.myPlayer)
				target.AddBuff(buff, ticks, quiet: false);
			else if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.AddPlayerBuff, -1, -1, null, target.whoAmI, buff, ticks);
		}
	}
}
