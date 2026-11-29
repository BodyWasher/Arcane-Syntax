using System.Collections.Generic;
using ArcaneSyntax.Core.Net;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Sentence
{
	/// <summary>Sentence mark on a creature: stores all damage taken (<see cref="HitEffect"/>: hits and damage over time), then calls the blade (<see cref="SentenceBlade"/>) for stored x share.
	/// Lights circle the target and ignite one by one, the last at the strike; drawn by hand (dust is cut by the quality setting). Runs on every client (SpellNet); damage comes from the caster only.</summary>
	public class SentencedNPC : GlobalNPC
	{
		const int Lights = 8;

		struct Ember
		{
			public Vector2 Pos, Vel;
			public int Age, Life;
			public float Size;
			public Color Color;
		}

		SpellCast cast;
		int left, total;
		float share;
		int taken;
		int lit;               // lights burning
		int waiting;           // sentence passed, blade falling: lights burn until impact (fallback in ticks)
		int[] litAt;           // tick each light ignited (for the ignition flash)
		List<Ember> embers;    // allocated in Mark: a field initializer would be shared by all NPCs

		public override bool InstancePerEntity => true;

		public bool Marked => left > 0;

		bool Shown => Marked || waiting > 0;

		public override void Load() => SpellNet.Register(nameof(SentencedNPC), r => {
			var npc = r.ReadNpc();
			int ticks = r.ReadInt32();
			float share = r.ReadSingle();
			if (npc != null)
				Mark(npc, null, ticks, share);
		});

		public static void Mark(NPC npc, SpellCast cast, int ticks, float share) {
			var s = npc.GetGlobalNPC<SentencedNPC>();
			if (s.Shown)
				return;   // sentence already passed, waiting for execution
			SpellNet.Send(nameof(SentencedNPC), w => {
				w.WriteNpc(npc);
				w.Write(ticks);
				w.Write(share);
			});
			using var synced = Core.Net.FxMirror.Pause();   // every client runs Mark itself
			s.cast = cast;
			s.left = s.total = ticks;
			s.share = share;
			s.taken = 0;
			s.lit = 0;
			s.litAt = new int[Lights];
			s.embers ??= new List<Ember>();
			SoundEngine.PlaySound(SoundID.Item119 with { Pitch = -0.3f, Volume = 0.35f, MaxInstances = 3 }, npc.Center);
		}

		public override void HitEffect(NPC npc, NPC.HitInfo hit) {
			if (Marked && hit.Damage > 0)
				taken += hit.Damage;
		}

		/// <summary>Radius of the light circle: slightly wider than the creature.</summary>
		static float Ring(NPC npc) => System.Math.Max(npc.width, npc.height) * 0.6f + 18f;

		static Vector2 LightAt(NPC npc, int i) {
			float a = -MathHelper.PiOver2 + MathHelper.TwoPi * i / Lights;   // first light on top, then clockwise
			return npc.Center + new Vector2(0f, npc.gfxOffY) + a.ToRotationVector2() * Ring(npc);
		}

		/// <summary>How heavy the sentence is: 0 empty, 1 at 15% of the target's life stored or more.</summary>
		float Heat(NPC npc) => MathHelper.Clamp(taken / (npc.lifeMax * 0.15f + 1f), 0f, 1f);

		Color Ink(NPC npc) => Color.Lerp(new Color(255, 215, 130), new Color(255, 55, 40), Heat(npc));

		public override void PostAI(NPC npc) {
			if (embers != null)
				for (int i = embers.Count - 1; i >= 0; i--) {
					var e = embers[i];
					if (++e.Age >= e.Life) {
						embers.RemoveAt(i);
						continue;
					}
					e.Vel.Y -= 0.02f;
					e.Vel *= new Vector2(0.94f, 0.97f);
					e.Pos += e.Vel + npc.velocity * 0.6f;
					embers[i] = e;
				}
			if (waiting > 0 && --waiting == 0)
				Burst(npc);   // the blade never arrived: the lights still burst
			if (!Marked)
				return;
			// lights ignite one by one, the last at the strike
			int shouldLit = System.Math.Min(Lights, 1 + (int)((total - left) / (float)total * Lights));
			while (lit < shouldLit) {
				litAt[lit] = total - left;
				if (!Main.dedServ)
					SoundEngine.PlaySound(SoundID.Item25 with { Pitch = -0.4f + 0.1f * lit, Volume = 0.2f, MaxInstances = 2 }, npc.Center);
				lit++;
			}
			if (!Main.dedServ) {
				var ink = Ink(npc);
				for (int i = 0; i < lit; i++)
					if (Main.rand.NextBool(4) && embers.Count < 90)
						embers.Add(new Ember {
							Pos = LightAt(npc, i) + Main.rand.NextVector2Circular(2f, 2f),
							Vel = new Vector2(Main.rand.NextFloat(-0.25f, 0.25f), -Main.rand.NextFloat(0.6f, 1.4f)),
							Life = Main.rand.Next(18, 34),
							Size = Main.rand.NextFloat(1.2f, 3f),   // smaller than the light (~4.5)
							Color = Color.Lerp(ink, Color.White, Main.rand.NextFloat(0.3f)),
						});
				Lighting.AddLight(npc.Center, ink.ToVector3() * 0.25f * lit / Lights);
			}
			if (--left > 0)
				return;
			// the sentence is carried out
			int damage = (int)(taken * share);
			if (cast != null && cast.Caster.whoAmI == Main.myPlayer && damage > 0) {
				SentenceBlade.Drop(cast, npc, damage);
				waiting = 64;   // lights wait for the blade (54 ticks of flight) and burst with it
			}
			else
				Burst(npc);
			cast = null;
		}

		public override void OnKill(NPC npc) {
			// died early: nobody to sentence
			left = 0;
			waiting = 0;
			cast = null;
		}

		/// <summary>The lights burst with the blade impact: each scatters sparks outward and up, then goes out.</summary>
		public static void Burst(NPC npc) {
			var s = npc.GetGlobalNPC<SentencedNPC>();
			if (s.lit <= 0 || s.embers == null) {
				s.waiting = 0;
				return;
			}
			if (!Main.dedServ) {
				var ink = s.Ink(npc);
				for (int i = 0; i < s.lit; i++) {
					var at = LightAt(npc, i);
					var outward = (at - npc.Center).SafeNormalize(-Vector2.UnitY);
					for (int k = 0; k < 7; k++)
						s.embers.Add(new Ember {
							Pos = at,
							Vel = outward.RotatedByRandom(0.6f) * Main.rand.NextFloat(2.5f, 6.5f) - new Vector2(0f, Main.rand.NextFloat(0.5f, 2f)),
							Life = Main.rand.Next(20, 36),
							Size = Main.rand.NextFloat(1.6f, 3.6f),
							Color = Color.Lerp(ink, Color.White, Main.rand.NextFloat(0.5f)),
						});
				}
			}
			s.waiting = 0;
			s.lit = 0;
		}

		public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
			if (npc.IsABestiaryIconDummy)
				return;
			if (embers != null)
				foreach (var e in embers) {
					float u = e.Age / (float)e.Life;
					float fade = u < 0.15f ? u / 0.15f : 1f - (u - 0.15f) / 0.85f;
					SoftGlow.Draw(e.Pos, e.Color * (0.45f * fade), e.Size * 2.4f);
					SoftGlow.Draw(e.Pos, Color.Lerp(e.Color, Color.White, 0.5f) * fade, e.Size * (1f - 0.4f * u));
				}
			if (!Shown)
				return;
			var ink = Ink(npc);
			int now = total - left;
			float time = (float)Main.timeForVisualEffects;
			for (int i = 0; i < lit; i++) {
				var at = LightAt(npc, i);
				int age = now - litAt[i];
				float pop = System.Math.Max(0f, 1f - age / 10f);   // ignition flash
				float flicker = 0.85f + 0.15f * System.MathF.Sin(time * 0.35f + i * 1.7f);
				SoftGlow.Draw(at, ink * (0.4f * flicker + 0.4f * pop), 11f + 10f * pop);
				SoftGlow.Draw(at, Color.Lerp(ink, Color.White, 0.55f) * flicker, 4.5f + 2f * pop);
			}
			// just before the impact all lights flare at once and stay so while the blade falls
			if (waiting > 0)
				for (int i = 0; i < lit; i++)
					SoftGlow.Draw(LightAt(npc, i), Color.White * 0.55f, 6f);
			else if (left < 20)
				for (int i = 0; i < lit; i++)
					SoftGlow.Draw(LightAt(npc, i), Color.White * (0.5f * (1f - left / 20f)), 6f);
		}
	}
}
