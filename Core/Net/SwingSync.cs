using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Net
{
	/// <summary>
	/// The book or scroll in the caster's hand, shown to the other players. Their clients do not run this player's
	/// swing for every form (Great Cursor clicks, Slash holding the arm), so the owner sends angle, length and facing
	/// after each cast.
	/// </summary>
	public static class SwingSync
	{
		public static void Send(Player player) => SpellNet.Send(nameof(SwingSync), w => {
			w.Write((byte)player.whoAmI);
			w.Write(player.itemRotation);
			w.Write((short)player.itemAnimationMax);
			w.Write((sbyte)player.direction);
		});

		internal class SwingSyncSystem : ModSystem
		{
			public override void Load() => SpellNet.Register(nameof(SwingSync), r => {
				int who = r.ReadByte();
				float rotation = r.ReadSingle();
				int time = r.ReadInt16();
				int dir = r.ReadSByte();
				if (who >= Main.maxPlayers || !Main.player[who].active)
					return;
				var p = Main.player[who];
				p.itemRotation = rotation;
				p.itemAnimationMax = System.Math.Max(1, time);
				p.itemAnimation = System.Math.Max(p.itemAnimation, p.itemAnimationMax);
				p.direction = dir;
				Send(p);   // on the server: pass it on to the other clients
			});
		}
	}
}
