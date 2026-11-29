using System.Collections.Generic;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Spirit
{
	/// <summary>
	/// Looks like a Wisp (big glow) but paler and flickering; built-in Homing (sharp turn) and two built-in hops: after a hit it looks for the next target. Accelerates from the start to <see cref="MaxSpeed"/>.
	/// <see cref="ReturnDelay"/> after the first hit it returns to the first target and hits it once more (on top of the hops). Lives 5 s.
	/// </summary>
	public class SpiritBolt : SpellBolt
	{
		const float Acceleration = 0.35f;
		const float MaxSpeed = 16f;
		const int ReturnDelay = 30;

		int firstTarget = -1;
		int returnIn;
		bool returned;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.timeLeft = 300;
		}

		protected override void Steer() {
			float speed = Projectile.velocity.Length();
			float max = MaxSpeed * SpeedMultiplier;
			if (speed < max)
				Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * System.Math.Min(speed + Acceleration * SpeedMultiplier, max);
			if (returnIn > 0 && --returnIn == 0) {
				if (Target is NPC first) {
					ForgetHit(first.whoAmI);   // can be hit again now
					returned = true;
				}
			}
		}

		NPC Target => firstTarget >= 0 && firstTarget < Main.maxNPCs && Main.npc[firstTarget] is { active: true } npc && SpellCast.CanTarget(npc) ? npc : null;

		protected override NPC ForcedTarget => returned ? Target : null;

		protected override void OnStrike(NPC npc) {
			if (firstTarget < 0) {
				firstTarget = npc.whoAmI;
				returnIn = ReturnDelay;
				GrantPierce(1);   // the return hit is on top of the normal hops
				Projectile.timeLeft = System.Math.Max(Projectile.timeLeft, ReturnDelay + 60);
			}
			else if (returned && npc.whoAmI == firstTarget) {
				returned = false;
				firstTarget = int.MaxValue;   // returned: does not return again
			}
		}

		protected override int BaseHoming => 3;

		protected override int BasePierce => 2;

		protected override float DrawScale => 2.2f;

		/// <summary>Recent positions for the smooth ribbon trail (like Singularity); the list is not created in a field initializer.</summary>
		List<Vector2> trail;
		const int TrailLength = 16;
		static readonly List<Vector2> drawn = new();

		protected override void Trail(Color ink) {
			trail ??= new List<Vector2>();
			trail.Insert(0, Projectile.Center);
			if (trail.Count > TrailLength)
				trail.RemoveAt(trail.Count - 1);
			if (Main.rand.NextBool(2))
				InkSparks.Spawn(Projectile.Center + Main.rand.NextVector2Circular(6f, 6f), -Projectile.velocity * 0.15f, Color.Lerp(ink, Color.White, 0.5f) * 0.7f, 0.9f);
		}

		/// <summary>Clear body: smooth ribbon trail in the spell color, bright shell (dense glow plus white core), weaker flicker.</summary>
		public override bool PreDraw(ref Color lightColor) {
			var ink = Ink;
			float flicker = 0.88f + 0.12f * (float)System.Math.Sin(Main.GameUpdateCount * 0.4f + Projectile.whoAmI);
			float w = GlowWidth * DrawScale;
			// ribbon head sits where the spirit is drawn now: trail points are written in AI before the step, so the ribbon would lag a step
			if (trail is { Count: >= 1 }) {
				drawn.Clear();
				drawn.Add(Projectile.Center);
				foreach (var p in trail)
					if (Vector2.DistanceSquared(p, drawn[^1]) > 1f)
						drawn.Add(p);
				if (drawn.Count >= 2)
					Ribbons.Draw(drawn, t => 9f * w * System.MathF.Pow(1f - t, 1.6f), ink, 1f, Main.GlobalTimeWrappedHourly * 4f);
			}
			var c = Projectile.Center;
			SoftGlow.Draw(c, ink * flicker, 16f * w);
			SoftGlow.Draw(c, Color.Lerp(ink, Color.White, 0.4f) * flicker, 9f * w);
			SoftGlow.Draw(c, Color.White * flicker, 4.5f * w);
			return false;
		}
	}
}
