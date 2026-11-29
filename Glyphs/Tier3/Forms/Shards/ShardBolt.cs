using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Forms.Shards
{
	/// <summary>Small fast bolt that slows smoothly to a stop (~45 tiles in ~2 s) and pops. It lives over a second, so the stage after a Delay still fires.</summary>
	public class ShardBolt : SpellBolt
	{
		const float Drag = 0.983f;
		const float StopSpeed = 0.6f;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.timeLeft = 120;
		}

		protected override int BaseSize => 6;

		/// <summary>Ticks the shard hangs after stopping (a second per Extend), still hitting.</summary>
		int linger;

		protected override void OnExtend(int count) {
			int add = 60 * count;
			linger += add;
			Projectile.timeLeft += add;
		}

		protected override void Steer() {
			if (Projectile.velocity == Vector2.Zero) {
				if (--linger <= 0) {
					EndFlight();
					Projectile.Kill();
				}
				return;
			}
			Projectile.velocity *= Drag;
			if (Projectile.velocity.Length() < StopSpeed) {
				if (linger > 0) {
					Projectile.velocity = Vector2.Zero;   // stopped: hangs and hits anything that enters it
					return;
				}
				EndFlight();
				Projectile.Kill();
			}
		}

		/// <summary>Per-shard size 0.7-1.35; visual only.</summary>
		float look;

		float Look => look > 0f ? look : look = Main.rand.NextFloat(0.7f, 1.35f);

		protected override void Trail(Color ink) {
			InkSparks.Spawn(Projectile.Center, Vector2.Zero, Color.Lerp(ink, Color.White, 0.3f), 0.6f * DustSize * Look);
		}

		// broken crystal: pixels fly through the target along the shard's path
		protected override Vector2 BurstDirection => Projectile.velocity;

		/// <summary>Hit: the shard breaks; pixel shards and sparks fan out past the target, a flash, glass sound.</summary>
		protected override void OnStrike(NPC npc) {
			var ink = Ink;
			var dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
			float k = Look * Width;
			InkPixels.Burst(Projectile.Center, (int)(28 * k), 9f, Style, ink, dir, 1.1f, 30, InkPixels.Kind.Spark);
			InkPixels.Burst(Projectile.Center, (int)(14 * k), 6f, Style, ink, dir, 1.4f, 36, InkPixels.Kind.Crust);
			for (int i = 0; i < 8; i++)
				InkSparks.Spawn(Projectile.Center, dir.RotatedByRandom(0.6f) * Main.rand.NextFloat(3f, 9f), Main.rand.NextBool(3) ? Color.White : Color.Lerp(ink, Color.White, 0.4f),
					Main.rand.NextFloat(1f, 1.5f) * Look, InkSparks.Motion.Burst);
			SoundEngine.PlaySound(SoundID.Item27 with { Volume = 0.45f, Pitch = 0.2f, PitchVariance = 0.3f, MaxInstances = 6 }, Projectile.Center);
		}

		/// <summary>Pops at the end of flight into sparks and pixels of its color.</summary>
		public override void OnKill(int timeLeft) {
			var ink = Ink;
			for (int i = 0; i < 8; i++)
				InkSparks.Spawn(Projectile.Center, Main.rand.NextVector2Circular(2.5f, 2.5f), ink, 0.9f * DustSize * Look);
			InkPixels.Burst(Projectile.Center, (int)(12 * Look), 3f, Style, ink, life: 28);
			SoundEngine.PlaySound(SoundID.Item27 with { Volume = 0.25f, MaxInstances = 4 }, Projectile.Center);
		}

		/// <summary>Sharp crystal: an elongated diamond along the flight (dark edge, spell-colored body, light ridge) with a soft glow, drawn as line slices; widest a third from the tail.</summary>
		public override bool PreDraw(ref Color lightColor) {
			var ink = Ink;
			var c = Projectile.Center;
			float k = Look * Width;
			var dir = Projectile.velocity.LengthSquared() > 0.01f ? Projectile.velocity.SafeNormalize(Vector2.UnitX) : (Projectile.rotation).ToRotationVector2();
			SoftGlow.Draw(c, ink * 0.55f, 12f * k);
			float len = 22f * k, wide = 7f * k;
			var tail = c - dir * len * 0.45f;
			Crystal(tail, dir, len + 2f, wide + 2f, Color.Lerp(ink, Color.Black, 0.45f));
			Crystal(tail, dir, len, wide, Color.Lerp(ink, Color.White, 0.25f));
			Crystal(tail + dir * len * 0.1f, dir, len * 0.8f, wide * 0.35f, Color.Lerp(ink, Color.White, 0.85f));
			return false;
		}

		static void Crystal(Vector2 tail, Vector2 dir, float len, float wide, Color color) {
			const int Slices = 10;
			float step = len / Slices;
			for (int i = 0; i < Slices; i++) {
				float t = (i + 0.5f) / Slices;
				float w = t < 0.32f ? t / 0.32f : (1f - t) / 0.68f;   // diamond: widest a third from the tail, long tip
				Strokes.Line(tail + dir * (i * step), tail + dir * ((i + 1) * step + 0.5f), color, System.Math.Max(1f, wide * w));
			}
		}
	}
}
