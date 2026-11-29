using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Net
{
	/// <summary>
	/// One packet channel for spell state that vanilla does not sync (docs/guide/multiplayer.md). Pattern: a state class applies
	/// the state locally and calls <see cref="Send"/> with its arguments; the server applies the same call and forwards it
	/// to every other client, so the state (and the visuals it drives) runs everywhere and the server owns the NPC.
	/// Handlers register by name, so Core knows no concrete glyph.
	/// </summary>
	public static class SpellNet
	{
		static readonly Dictionary<string, Action<BinaryReader>> handlers = new();
		static readonly List<string> names = new();
		static bool receiving;
		static int from = -1;

		/// <summary>True while a packet is being applied: a client must not echo it back.</summary>
		public static bool Receiving => receiving;

		/// <summary>Register a message; call from a type's Load (same order on every side, ids are by name).</summary>
		public static void Register(string name, Action<BinaryReader> handler) {
			if (handlers.ContainsKey(name))
				return;
			handlers[name] = handler;
			names.Add(name);
			names.Sort(StringComparer.Ordinal);
		}

		internal static void Unload() {
			handlers.Clear();
			names.Clear();
		}

		/// <summary>
		/// Send a state change: a client sends it to the server (not while applying a received one); the server sends it
		/// to every client except the one it came from. Single player: nothing.
		/// </summary>
		public static void Send(string name, Action<BinaryWriter> write) {
			if (Main.netMode == NetmodeID.SinglePlayer || Main.netMode == NetmodeID.MultiplayerClient && receiving)
				return;
			int id = names.IndexOf(name);
			if (id < 0)
				return;
			var p = ModContent.GetInstance<ArcaneSyntax>().GetPacket();
			p.Write((byte)id);
			write(p);
			p.Send(-1, Main.netMode == NetmodeID.Server ? from : -1);
		}

		internal static void Handle(BinaryReader reader, int whoAmI) {
			int id = reader.ReadByte();
			if (id >= names.Count)
				return;
			receiving = true;
			from = Main.netMode == NetmodeID.Server ? whoAmI : -1;
			try {
				handlers[names[id]](reader);
			}
			finally {
				receiving = false;
				from = -1;
			}
		}

		/// <summary>
		/// Send the projectile's whole state now (ai, position, velocity, extra AI). Call after setting it up right after
		/// spawning: the spawn packet left before the setup, and a later netUpdate can come too late (others saw bare bolts).
		/// </summary>
		public static void SyncProjectile(Projectile p) {
			if (Main.netMode == NetmodeID.MultiplayerClient && p.owner == Main.myPlayer && p.active)
				NetMessage.SendData(MessageID.SyncProjectile, -1, -1, null, p.whoAmI);
		}

		public static void WriteNpc(this BinaryWriter w, NPC npc) => w.Write((short)npc.whoAmI);

		/// <summary>The NPC or null if it is gone (read every other field before returning on null).</summary>
		public static NPC ReadNpc(this BinaryReader r) {
			int i = r.ReadInt16();
			return i >= 0 && i < Main.maxNPCs && Main.npc[i].active ? Main.npc[i] : null;
		}

		public static void WriteColor(this BinaryWriter w, Color c) => w.Write(c.PackedValue);

		public static Color ReadColor(this BinaryReader r) => new() { PackedValue = r.ReadUInt32() };

		public static void WriteVector(this BinaryWriter w, Vector2 v) {
			w.Write(v.X);
			w.Write(v.Y);
		}

		public static Vector2 ReadVector(this BinaryReader r) => new(r.ReadSingle(), r.ReadSingle());
	}

	internal class SpellNetSystem : ModSystem
	{
		public override void Unload() => SpellNet.Unload();
	}
}
