using ArcaneSyntax.Core.Net;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Common
{
	/// <summary>
	/// Eased shove (Push, Launch, Pull): the creature covers a set path in a set number of ticks on a sineOut curve, a sharp start and a soft end.
	/// Speed is set each tick, so blocks still stop it (vanilla collision). A repeat adds its path to the remainder. Synced to every client (SpellNet).
	/// </summary>
	public class ShovedNPC : GlobalNPC
	{
		Vector2 total;
		int t, ticks;
		Color ink;

		public override bool InstancePerEntity => true;

		/// <summary>Shove by <paramref name="path"/> over <paramref name="ticks"/>; <paramref name="ink"/> is the trail colour while it lasts.</summary>
		public override void Load() => SpellNet.Register(nameof(ShovedNPC), r => {
			var npc = r.ReadNpc();
			var path = r.ReadVector();
			int ticks = r.ReadInt32();
			var ink = r.ReadColor();
			if (npc != null)
				Start(npc, path, ticks, ink);
		});

		public static void Start(NPC npc, Vector2 path, int ticks, Color ink) {
			SpellNet.Send(nameof(ShovedNPC), w => {
				w.WriteNpc(npc);
				w.WriteVector(path);
				w.Write(ticks);
				w.WriteColor(ink);
			});
			var s = npc.GetGlobalNPC<ShovedNPC>();
			s.ink = ink;
			if (s.ticks > 0) {
				s.total = s.Left() + path;   // repeat: remaining path plus the new one, curve restarts
			}
			else
				s.total = path;
			s.t = 0;
			s.ticks = System.Math.Max(2, ticks);
		}

		Vector2 Left() => total * (1f - Shove.Ease(t / (float)ticks));

		public override void PostAI(NPC npc) {
			if (ticks <= 0)
				return;
			npc.velocity = total * (Shove.Ease((t + 1) / (float)ticks) - Shove.Ease(t / (float)ticks));
			Core.Visuals.Booms.Trail(npc, ink);
			if (++t >= ticks) {
				ticks = 0;
				if (Main.netMode == Terraria.ID.NetmodeID.Server)
					npc.netUpdate = true;   // settle the end position on every client
			}
		}
	}

	/// <summary>Same for a player (Push and Launch on self): velocity is set before movement, no fall damage.</summary>
	public class ShovedPlayer : ModPlayer
	{
		Vector2 total;
		int t, ticks;
		Color ink;

		public override void Load() => SpellNet.Register(nameof(ShovedPlayer), r => {
			int who = r.ReadByte();
			var path = r.ReadVector();
			int ticks = r.ReadInt32();
			var ink = r.ReadColor();
			if (who < Main.maxPlayers && Main.player[who].active)
				Main.player[who].GetModPlayer<ShovedPlayer>().Start(path, ticks, ink);
		});

		public void Start(Vector2 path, int ticks, Color ink) {
			SpellNet.Send(nameof(ShovedPlayer), w => {
				w.Write((byte)Player.whoAmI);
				w.WriteVector(path);
				w.Write(ticks);
				w.WriteColor(ink);
			});
			this.ink = ink;
			total = this.ticks > 0 ? total * (1f - Shove.Ease(t / (float)this.ticks)) + path : path;
			t = 0;
			this.ticks = System.Math.Max(2, ticks);
		}

		public override void PreUpdateMovement() {
			if (ticks <= 0)
				return;
			Player.velocity = total * (Shove.Ease((t + 1) / (float)ticks) - Shove.Ease(t / (float)ticks));
			Player.fallStart = (int)(Player.position.Y / 16f);
			Core.Visuals.Booms.Trail(Player, ink);
			if (++t >= ticks)
				ticks = 0;
		}
	}

	public static class Shove
	{
		/// <summary>sineOut: sin(u·π/2).</summary>
		public static float Ease(float u) => System.MathF.Sin(MathHelper.Clamp(u, 0f, 1f) * MathHelper.PiOver2);
	}
}
