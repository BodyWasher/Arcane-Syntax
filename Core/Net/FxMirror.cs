using System;
using System.IO;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using ReLogic.Utilities;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Net
{
	/// <summary>
	/// Shows a spell's look to the other players. While an effect runs on the caster's client (<see cref="Record"/>),
	/// every particle call (sparks, ink pixels, rings, hearts) and positioned sound is written down; once a tick the
	/// batch goes to the server, which forwards it, and the other clients replay the same calls. Effects call the
	/// visuals as usual and need no network code. Looks driven by synced states and projectiles already run everywhere
	/// and must not be recorded twice (<see cref="Pause"/>). Screen effects (shake, hit frames) are personal and are
	/// not mirrored.
	/// </summary>
	public static class FxMirror
	{
		enum Op : byte { Spark, Pixel, Burst, Shed, Gather, GatherTo, Ring, Impact, Hearts, Sound }

		/// <summary>Bytes per tick at most; past that the rest of the tick's particles are local only.</summary>
		const int Budget = 16 * 1024;

		static int recording, paused, muted;
		static MemoryStream buffer;
		static BinaryWriter w;
		static int entries;

		/// <summary>Writing is on: inside an effect, on a multiplayer client, not replaying someone else's.</summary>
		static bool Active => recording > 0 && paused == 0 && muted == 0 && Main.netMode == NetmodeID.MultiplayerClient
			&& !SpellNet.Receiving && (buffer == null || buffer.Length < Budget);

		public readonly struct Scope : IDisposable
		{
			readonly int kind;
			internal Scope(int kind) => this.kind = kind;

			public void Dispose() {
				switch (kind) {
					case 0: recording--; break;
					case 1: paused--; break;
					case 2: muted--; break;
				}
			}
		}

		/// <summary>Record the visuals made until the scope ends (an effect applied to a target).</summary>
		public static Scope Record() {
			recording++;
			return new Scope(0);
		}

		/// <summary>Do not record inside: the look comes from a synced state that every client runs itself.</summary>
		public static Scope Pause() {
			paused++;
			return new Scope(1);
		}

		/// <summary>A recorded call made of smaller calls (a burst of pixels): the parts are not recorded again.</summary>
		public static Scope Mute() {
			muted++;
			return new Scope(2);
		}

		static BinaryWriter Begin(Op op) {
			if (buffer == null) {
				buffer = new MemoryStream();
				w = new BinaryWriter(buffer);
			}
			w.Write((byte)op);
			entries++;
			return w;
		}

		public static void Spark(Vector2 at, Vector2 vel, Color color, float scale, InkSparks.Motion motion, bool glow) {
			if (!Active)
				return;
			var b = Begin(Op.Spark);
			b.WriteVector(at);
			b.WriteVector(vel);
			b.WriteColor(color);
			b.Write(scale);
			b.Write((byte)((byte)motion | (glow ? 0x80 : 0)));
		}

		public static void Pixel(Vector2 at, Vector2 vel, int life, InkStyle style, Color ink, InkPixels.Kind kind, bool big, float gravity) {
			if (!Active)
				return;
			var b = Begin(Op.Pixel);
			b.WriteVector(at);
			b.WriteVector(vel);
			b.Write((short)life);
			b.Write((byte)style);
			b.WriteColor(ink);
			b.Write((byte)((byte)kind | (big ? 0x80 : 0)));
			b.Write(gravity);
		}

		public static void Burst(Vector2 at, int n, float speed, InkStyle style, Color ink, Vector2 dir, float spread, int life, InkPixels.Kind kind, bool big) {
			if (!Active)
				return;
			var b = Begin(Op.Burst);
			b.WriteVector(at);
			b.Write((short)n);
			b.Write(speed);
			b.Write((byte)style);
			b.WriteColor(ink);
			b.WriteVector(dir);
			b.Write(spread);
			b.Write((short)life);
			b.Write((byte)((byte)kind | (big ? 0x80 : 0)));
		}

		public static void Shed(Vector2 a, Vector2 c, Vector2 edgeVel, int n, InkStyle style, Color ink, int life) {
			if (!Active)
				return;
			var b = Begin(Op.Shed);
			b.WriteVector(a);
			b.WriteVector(c);
			b.WriteVector(edgeVel);
			b.Write((short)n);
			b.Write((byte)style);
			b.WriteColor(ink);
			b.Write((short)life);
		}

		public static void Gather(Vector2 target, float radius, int n, int life, InkStyle style, Color ink, InkPixels.Kind kind) {
			if (!Active)
				return;
			var b = Begin(Op.Gather);
			b.WriteVector(target);
			b.Write(radius);
			b.Write((short)n);
			b.Write((short)life);
			b.Write((byte)style);
			b.WriteColor(ink);
			b.Write((byte)kind);
		}

		public static void GatherTo(Entity to, Vector2 from, float spread, int n, int life, InkStyle style, Color ink, InkPixels.Kind kind) {
			if (!Active || !WriteableEntity(to))
				return;
			var b = Begin(Op.GatherTo);
			WriteEntity(b, to);
			b.WriteVector(from);
			b.Write(spread);
			b.Write((short)n);
			b.Write((short)life);
			b.Write((byte)style);
			b.WriteColor(ink);
			b.Write((byte)kind);
		}

		public static void Ring(Vector2 at, Vector2 dir, float width, Color ink, int life) {
			if (!Active)
				return;
			var b = Begin(Op.Ring);
			b.WriteVector(at);
			b.WriteVector(dir);
			b.Write(width);
			b.WriteColor(ink);
			b.Write((short)life);
		}

		public static void Impact(Vector2 at, float width, Color ink) {
			if (!Active)
				return;
			var b = Begin(Op.Impact);
			b.WriteVector(at);
			b.Write(width);
			b.WriteColor(ink);
		}

		public static void Hearts(Entity who, int count) {
			if (!Active || !WriteableEntity(who))
				return;
			var b = Begin(Op.Hearts);
			WriteEntity(b, who);
			b.Write((byte)count);
		}

		static void Sound(in SoundStyle style, Vector2 at) {
			if (!Active || string.IsNullOrEmpty(style.SoundPath))
				return;
			var b = Begin(Op.Sound);
			b.Write(style.SoundPath);
			var variants = style.Variants;
			b.Write((byte)Math.Min(variants.Length, 255));
			for (int i = 0; i < variants.Length && i < 255; i++)
				b.Write(variants[i]);
			b.Write(style.Volume);
			b.Write(style.Pitch);
			b.Write(style.PitchVariance);
			b.Write((byte)Math.Clamp(style.MaxInstances, 0, 255));
			b.WriteVector(at);
		}

		static bool WriteableEntity(Entity e) => e is NPC or Player;

		static void WriteEntity(BinaryWriter b, Entity e) {
			b.Write(e is Player);
			b.Write((short)e.whoAmI);
		}

		static Entity ReadEntity(BinaryReader r) {
			bool player = r.ReadBoolean();
			int i = r.ReadInt16();
			if (player)
				return i >= 0 && i < Main.maxPlayers && Main.player[i].active ? Main.player[i] : null;
			return i >= 0 && i < Main.maxNPCs && Main.npc[i].active ? Main.npc[i] : null;
		}

		static void Flush() {
			if (entries == 0 || buffer == null)
				return;
			var bytes = buffer.ToArray();
			int n = entries;
			buffer.SetLength(0);
			entries = 0;
			SpellNet.Send(nameof(FxMirror), p => {
				p.Write((ushort)n);
				p.Write(bytes.Length);
				p.Write(bytes);
			});
		}

		static void Receive(BinaryReader r) {
			int n = r.ReadUInt16();
			var bytes = r.ReadBytes(r.ReadInt32());
			if (Main.netMode == NetmodeID.Server) {
				SpellNet.Send(nameof(FxMirror), p => {   // forward as is to the other clients
					p.Write((ushort)n);
					p.Write(bytes.Length);
					p.Write(bytes);
				});
				return;
			}
			using var ms = new MemoryStream(bytes);
			using var b = new BinaryReader(ms);
			for (int i = 0; i < n && ms.Position < ms.Length; i++)
				Replay(b);
		}

		static void Replay(BinaryReader b) {
			switch ((Op)b.ReadByte()) {
				case Op.Spark: {
					var at = b.ReadVector();
					var vel = b.ReadVector();
					var color = b.ReadColor();
					float scale = b.ReadSingle();
					int m = b.ReadByte();
					InkSparks.Spawn(at, vel, color, scale, (InkSparks.Motion)(m & 0x7F), (m & 0x80) != 0);
					break;
				}
				case Op.Pixel: {
					var at = b.ReadVector();
					var vel = b.ReadVector();
					int life = b.ReadInt16();
					var style = (InkStyle)b.ReadByte();
					var ink = b.ReadColor();
					int k = b.ReadByte();
					float gravity = b.ReadSingle();
					InkPixels.Spawn(at, vel, life, style, ink, (InkPixels.Kind)(k & 0x7F), (k & 0x80) != 0, gravity);
					break;
				}
				case Op.Burst: {
					var at = b.ReadVector();
					int n = b.ReadInt16();
					float speed = b.ReadSingle();
					var style = (InkStyle)b.ReadByte();
					var ink = b.ReadColor();
					var dir = b.ReadVector();
					float spread = b.ReadSingle();
					int life = b.ReadInt16();
					int k = b.ReadByte();
					InkPixels.Burst(at, n, speed, style, ink, dir, spread, life, (InkPixels.Kind)(k & 0x7F), (k & 0x80) != 0);
					break;
				}
				case Op.Shed: {
					var a = b.ReadVector();
					var c = b.ReadVector();
					var vel = b.ReadVector();
					int n = b.ReadInt16();
					var style = (InkStyle)b.ReadByte();
					var ink = b.ReadColor();
					int life = b.ReadInt16();
					InkPixels.Shed(a, c, vel, n, style, ink, life);
					break;
				}
				case Op.Gather: {
					var at = b.ReadVector();
					float radius = b.ReadSingle();
					int n = b.ReadInt16(), life = b.ReadInt16();
					var style = (InkStyle)b.ReadByte();
					var ink = b.ReadColor();
					var kind = (InkPixels.Kind)b.ReadByte();
					InkPixels.Gather(at, radius, n, life, style, ink, kind);
					break;
				}
				case Op.GatherTo: {
					var to = ReadEntity(b);
					var from = b.ReadVector();
					float spread = b.ReadSingle();
					int n = b.ReadInt16(), life = b.ReadInt16();
					var style = (InkStyle)b.ReadByte();
					var ink = b.ReadColor();
					var kind = (InkPixels.Kind)b.ReadByte();
					if (to != null)
						InkPixels.GatherTo(to, from, spread, n, life, style, ink, kind);
					break;
				}
				case Op.Ring: {
					var at = b.ReadVector();
					var dir = b.ReadVector();
					float width = b.ReadSingle();
					var ink = b.ReadColor();
					int life = b.ReadInt16();
					Booms.Ring(at, dir, width, ink, life);
					break;
				}
				case Op.Impact: {
					var at = b.ReadVector();
					float width = b.ReadSingle();
					var ink = b.ReadColor();
					Booms.Impact(at, width, ink);
					break;
				}
				case Op.Hearts: {
					var who = ReadEntity(b);
					int count = b.ReadByte();
					if (who != null)
						HealHearts.Spawn(who, count);
					break;
				}
				case Op.Sound: {
					string path = b.ReadString();
					int nv = b.ReadByte();
					var variants = new int[nv];
					for (int i = 0; i < nv; i++)
						variants[i] = b.ReadInt32();
					var style = nv > 0 ? new SoundStyle(path, variants) : new SoundStyle(path);
					style.Volume = b.ReadSingle();
					style.Pitch = b.ReadSingle();
					style.PitchVariance = b.ReadSingle();
					style.MaxInstances = b.ReadByte();
					var at = b.ReadVector();
					SoundEngine.PlaySound(style, at);
					break;
				}
			}
		}

		internal class Pump : ModSystem
		{
			public override void Load() {
				SpellNet.Register(nameof(FxMirror), Receive);
				if (!Main.dedServ)
					On_SoundEngine.PlaySound_refSoundStyle_Nullable1_SoundUpdateCallback += OnSound;
			}

			public override void Unload() {
				buffer = null;
				w = null;
				entries = recording = paused = muted = 0;
			}

			static SlotId OnSound(On_SoundEngine.orig_PlaySound_refSoundStyle_Nullable1_SoundUpdateCallback orig, ref SoundStyle style, Vector2? position, SoundUpdateCallback callback) {
				if (position.HasValue)
					Sound(style, position.Value);
				return orig(ref style, position, callback);
			}

			public override void PostUpdateEverything() => Flush();

			public override void OnWorldUnload() {
				buffer?.SetLength(0);
				entries = recording = paused = muted = 0;
			}
		}
	}
}
