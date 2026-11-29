using System.Collections.Generic;
using ArcaneSyntax.Core.Net;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Daybreak
{
	/// <summary>Daybreak heat on a creature: own damage over time ramping x1 to x<see cref="MaxHeat"/>, plus embers drawn by hand (<see cref="SoftGlow"/>) because dust is cut by the quality setting.
	/// Runs on every client (SpellNet); damage comes from the caster only.</summary>
	public class DaybreakNPC : GlobalNPC
	{
		/// <summary>Damage multiplier at full heat.</summary>
		public const float MaxHeat = 3f;

		/// <summary>Ember cap per creature, so a big boss does not draw hundreds.</summary>
		const int MaxEmbers = 90;

		struct Ember
		{
			public Vector2 Pos, Vel;
			public int Age, Life;
			public float Size, Phase;
		}

		float dps;
		int left;
		int rampTicks;
		int elapsed;
		float spawnDebt;
		float ashDebt;
		List<Ember> embers;   // allocated in Apply/PostAI: a field initializer would be shared by all NPCs

		public override bool InstancePerEntity => true;

		/// <summary>Heat from 0 to 1: the fraction of the ramp elapsed.</summary>
		float Heat => rampTicks <= 0 ? 0f : MathHelper.Clamp(elapsed / (float)rampTicks, 0f, 1f);

		/// <summary>Apply or refresh: keeps the larger dps (<paramref name="dps"/> already includes book power, Amplify and tempo) and the longer time; heat is not reset.</summary>
		public override void Load() => SpellNet.Register(nameof(DaybreakNPC), r => {
			var npc = r.ReadNpc();
			float dps = r.ReadSingle();
			int ticks = r.ReadInt32();
			if (npc != null)
				Apply(npc, dps, ticks);
		});

		public static void Apply(NPC npc, float dps, int ticks) {
			SpellNet.Send(nameof(DaybreakNPC), w => {
				w.WriteNpc(npc);
				w.Write(dps);
				w.Write(ticks);
			});
			var d = npc.GetGlobalNPC<DaybreakNPC>();
			if (d.left <= 0) {
				d.elapsed = 0;
				d.rampTicks = ticks;
				d.dps = dps;
			}
			else
				d.dps = MathHelper.Max(d.dps, dps);
			d.left = System.Math.Max(d.left, ticks);
		}

		public override void UpdateLifeRegen(NPC npc, ref int damage) {
			if (left <= 0)
				return;
			float now = dps * (1f + (MaxHeat - 1f) * Heat);
			if (npc.lifeRegen > 0)
				npc.lifeRegen = 0;
			npc.lifeRegen -= (int)(now * 2f);   // lifeRegen is in half HP per second
			int number = (int)(now / 4f) + 1;
			if (damage < number)
				damage = number;
		}

		public override void PostAI(NPC npc) {
			if (left > 0) {
				left--;
				elapsed++;
				if (!Main.dedServ)
					Emit(npc);
			}
			if (embers == null || embers.Count == 0)
				return;
			for (int i = embers.Count - 1; i >= 0; i--) {
				var e = embers[i];
				e.Age++;
				if (e.Age >= e.Life) {
					embers.RemoveAt(i);
					continue;
				}
				e.Phase += 0.15f;
				e.Vel.X += System.MathF.Sin(e.Phase) * 0.06f;   // sway like sparks over a fire
				e.Vel.Y -= 0.03f;                               // heat pulls upward
				e.Pos += e.Vel + npc.velocity * 0.5f;           // half-follow the creature so embers do not detach
				embers[i] = e;
			}
		}

		/// <summary>New embers at the bottom of the hitbox: sparse at first, a dense stream near the end.</summary>
		void Emit(NPC npc) {
			float heat = Heat;
			float size = MathHelper.Clamp((npc.width + npc.height) / 60f, 0.7f, 2.5f);   // bigger creatures get more embers
			spawnDebt += MathHelper.Lerp(0.2f, 2.6f, heat * heat) * size;
			embers ??= new List<Ember>();
			while (spawnDebt >= 1f && embers.Count < MaxEmbers) {
				spawnDebt -= 1f;
				embers.Add(new Ember {
					Pos = new Vector2(npc.position.X + Main.rand.NextFloat(npc.width), npc.Bottom.Y - Main.rand.NextFloat(6f)),
					Vel = new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), -Main.rand.NextFloat(1.1f, 2.2f) * (1f + 0.7f * heat)),
					Life = Main.rand.Next(28, 48) + (int)(npc.height * 0.25f),
					Size = Main.rand.NextFloat(3f, 6f) * (0.7f + 0.7f * heat),
					Phase = Main.rand.NextFloat(MathHelper.TwoPi),
				});
			}
			spawnDebt = MathHelper.Min(spawnDebt, 1f);
			// ash: small long-lived sparks drift up and away; more with heat
			ashDebt += MathHelper.Lerp(0.4f, 3f, heat) * size;
			for (; ashDebt >= 1f; ashDebt -= 1f)
				Core.Visuals.InkSparks.Spawn(new Vector2(npc.position.X + Main.rand.NextFloat(npc.width), npc.position.Y + Main.rand.NextFloat(npc.height)),
					new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), -Main.rand.NextFloat(0.3f, 1.2f)),
					Color.Lerp(new Color(255, 150, 60), new Color(255, 235, 190), Main.rand.NextFloat(0.6f)), Main.rand.NextFloat(0.5f, 0.85f), Core.Visuals.InkSparks.Motion.Rise);
			Lighting.AddLight(npc.Center, 0.9f * (0.3f + heat), 0.5f * (0.3f + heat), 0.15f * (0.3f + heat));
			if (Main.rand.NextFloat() < 0.25f * heat) {
				var d = Dust.NewDustDirect(new Vector2(npc.position.X, npc.Bottom.Y - 8f), npc.width, 8, DustID.SolarFlare, 0f, -3f, 0, default, 0.9f + heat * 0.5f);
				d.noGravity = true;
				d.velocity.X *= 0.3f;
			}
		}

		public override void DrawEffects(NPC npc, ref Color drawColor) {
			if (left > 0)
				drawColor = Color.Lerp(drawColor, new Color(255, 190, 120).MultiplyRGB(drawColor), 0.15f + 0.35f * Heat);
		}

		public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
			if (npc.IsABestiaryIconDummy)
				return;
			if (left > 0) {
				// heat from below: a glow at the feet that grows with the ramp
				float heat = Heat;
				SoftGlow.Draw(new Vector2(npc.Center.X, npc.Bottom.Y - 4f), new Color(255, 140, 50) * (0.25f + 0.4f * heat), npc.width * (0.5f + 0.6f * heat) + 10f);
			}
			if (embers == null)
				return;
			foreach (var e in embers) {
				float t = e.Age / (float)e.Life;
				// white-yellow core to orange to dark red; fades and shrinks near the end
				var color = t < 0.35f
					? Color.Lerp(new Color(255, 250, 215), new Color(255, 185, 70), t / 0.35f)
					: Color.Lerp(new Color(255, 185, 70), new Color(200, 60, 25), (t - 0.35f) / 0.65f);
				float fade = t < 0.1f ? t / 0.1f : 1f - (t - 0.1f) / 0.9f;
				float size = e.Size * (1f - 0.55f * t);
				SoftGlow.Draw(e.Pos, color * (0.35f * fade), size * 2.6f);
				SoftGlow.Draw(e.Pos, Color.Lerp(color, Color.White, 0.5f) * fade, size * 0.9f);
			}
		}
	}
}
