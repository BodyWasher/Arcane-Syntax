using System.Collections.Generic;
using ArcaneSyntax.Core.Net;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Status
{
	/// <summary>
	/// Look of a spell debuff on a creature: while the debuff lasts, the creature
	/// drops ink pixels of the spell's material and colour every tick, more on big ones. Fire, shadow, light, wind and
	/// pure magic rise like sparks, poison, blood and water run down, ice and earth crumble. Several debuffs make
	/// several streams. Set by the Affliction family (<see cref="Glyphs.Families.AfflictionEffect"/>) for the debuff's
	/// duration; a repeat refreshes it. Visual only, synced to every client.
	/// </summary>
	public class AfflictionLook : GlobalNPC
	{
		/// <summary>How pixels leave the body: rise like sparks, run down like drops, crumble, or hang (a hold).</summary>
		public enum Motion : byte { Rise, Drip, Crumble, Hang }

		/// <summary>Motion by material when the glyph sets none.</summary>
		public static Motion MotionFor(InkStyle style) => style switch {
			InkStyle.Nature or InkStyle.Blood or InkStyle.Water => Motion.Drip,
			InkStyle.Frost or InkStyle.Earth => Motion.Crumble,
			_ => Motion.Rise,
		};

		struct Entry
		{
			public InkStyle Style;
			public Color Ink;
			public Motion Motion;
			public float Density;
			public int Left;
		}

		List<Entry> entries;   // created in Mark: a shared field initializer would be one list for all creatures

		public override bool InstancePerEntity => true;

		public override void Load() => SpellNet.Register(nameof(AfflictionLook), r => {
			var npc = r.ReadNpc();
			var style = (InkStyle)r.ReadByte();
			var ink = r.ReadColor();
			int ticks = r.ReadInt32();
			var motion = (Motion)r.ReadByte();
			float density = r.ReadSingle();
			if (npc != null)
				Mark(npc, style, ink, ticks, motion, density);
		});

		/// <summary>
		/// Put the look on a creature for <paramref name="ticks"/> (the same look again extends it). <paramref
		/// name="density"/> scales the pixel count (Venom: x2).
		/// </summary>
		public static void Mark(NPC npc, InkStyle style, Color ink, int ticks, Motion motion, float density = 1f) {
			if (ticks > 0)
				SpellNet.Send(nameof(AfflictionLook), w => {
					w.WriteNpc(npc);
					w.Write((byte)style);
					w.WriteColor(ink);
					w.Write(ticks);
					w.Write((byte)motion);
					w.Write(density);
				});
			if (Main.dedServ || ticks <= 0)
				return;
			var look = npc.GetGlobalNPC<AfflictionLook>();
			look.entries ??= new List<Entry>();
			for (int i = 0; i < look.entries.Count; i++)
				if (look.entries[i].Style == style && look.entries[i].Ink == ink && look.entries[i].Motion == motion) {
					var e = look.entries[i];
					e.Left = System.Math.Max(e.Left, ticks);
					look.entries[i] = e;
					return;
				}
			look.entries.Add(new Entry { Style = style, Ink = ink, Motion = motion, Density = density, Left = ticks });
		}

		public override void PostAI(NPC npc) {
			if (entries == null || entries.Count == 0 || Main.dedServ)
				return;
			// bigger creatures get more: 2 pixels per tick for a small one, up to 8 for a boss
			float size = MathHelper.Clamp((npc.width + npc.height) / 50f, 1f, 4f);
			for (int i = entries.Count - 1; i >= 0; i--) {
				var e = entries[i];
				if (--e.Left <= 0 || !npc.active) {
					// hold ended: the hanging pixels crumble (Stasis, Snare)
					if (e.Motion == Motion.Hang && npc.active)
						InkPixels.Burst(npc.Center, (int)(30 * size), 3f, e.Style, e.Ink, life: 34, kind: InkPixels.Kind.Crust);
					entries.RemoveAt(i);
					continue;
				}
				entries[i] = e;
				Emit(npc, e, size * e.Density);
			}
		}

		static void Emit(NPC npc, Entry e, float size) {
			int n = (int)(2f * size) + (Main.rand.NextFloat() < 2f * size % 1f ? 1 : 0);
			for (int k = 0; k < n; k++) {
				var at = npc.position + new Vector2(Main.rand.NextFloat(npc.width), Main.rand.NextFloat(npc.height));
				switch (e.Motion) {
					case Motion.Drip:
						// runs down: drops fall from the body
						InkPixels.Spawn(at, new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), Main.rand.NextFloat(0.2f, 1.2f)), Main.rand.Next(24, 40), e.Style, e.Ink,
							Main.rand.NextBool(3) ? InkPixels.Kind.Crust : InkPixels.Kind.Flow);
						break;
					case Motion.Crumble:
						// crumbles: crumbs to the sides and down
						InkPixels.Spawn(at, new Vector2(Main.rand.NextFloat(-1.2f, 1.2f), Main.rand.NextFloat(-0.8f, 0.6f)), Main.rand.Next(22, 36), e.Style, e.Ink,
							Main.rand.NextBool(2) ? InkPixels.Kind.Crust : InkPixels.Kind.Any);
						break;
					case Motion.Hang:
						// hangs: pixels freeze in a shell around the held target, no gravity
						var shell = npc.Center + Main.rand.NextVector2CircularEdge(npc.width * 0.6f + 8f, npc.height * 0.6f + 8f) * Main.rand.NextFloat(0.85f, 1.1f);
						InkPixels.Spawn(shell, Main.rand.NextVector2Circular(0.15f, 0.15f), Main.rand.Next(22, 34), e.Style, e.Ink, gravity: 0f);
						break;
					default:
						// rises: sparks go up and fade in flight
						InkPixels.Spawn(at, new Vector2(Main.rand.NextFloat(-0.7f, 0.7f), -Main.rand.NextFloat(2f, 4.5f)), Main.rand.Next(20, 34), e.Style, e.Ink,
							Main.rand.NextBool(2) ? InkPixels.Kind.Spark : InkPixels.Kind.Flow);
						break;
				}
			}
		}
	}
}
