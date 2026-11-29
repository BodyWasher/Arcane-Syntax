using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Nebula
{
	/// <summary>
	/// Nebula orb: 3 updates per tick; every 5 updates it looks for an enemy within <see cref="SeekRange"/> in line of sight and, once found, turns its velocity 1/30 toward it each update (a soft curve, not hard homing).
	/// If the target dies it searches again. Tail: two spirals of sparks in the spell color.
	/// </summary>
	public class NebulaBolt : SpellBolt
	{
		const float SeekRange = 250f;
		const int SeekEvery = 5;
		const float Turn = 1f / 30f;

		int locked = -1;
		int updates;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.extraUpdates = 2;
			Projectile.timeLeft = 180;
		}

		protected override int BaseSize => 24;   // big orb

		protected override float DrawScale => 4.5f;

		protected override void Steer() {
			updates++;
			if (Projectile.owner != Main.myPlayer)
				return;
			if (locked >= 0 && !(Main.npc[locked].active && CanStillHit(Main.npc[locked])))
				locked = -1;
			if (locked < 0 && updates % SeekEvery == 0)
				locked = Seek();
			if (locked >= 0) {
				float speed = NebulaForm.Speed * SpeedMultiplier;
				var want = (Main.npc[locked].Center - Projectile.Center).SafeNormalize(Projectile.velocity) * speed;
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, want, Turn);
				if (updates % 15 == 0)
					Projectile.netUpdate = true;
			}
		}

		int Seek() {
			int best = -1;
			float bestDist = SeekRange * Width;
			foreach (var npc in Main.ActiveNPCs) {
				if (!CanStillHit(npc))   // skips targets that cannot be hit (a shard may still seek its parent's target)
					continue;
				float d = Vector2.Distance(npc.Center, Projectile.Center);
				if (d < bestDist && Collision.CanHitLine(Projectile.Center, 1, 1, npc.Center, 1, 1)) {
					bestDist = d;
					best = npc.whoAmI;
				}
			}
			return best;
		}

		/// <summary>Double spiral of sparks around the path (like the vanilla orb, in the spell color).</summary>
		protected override void Trail(Color ink) {
			float phase = updates * MathHelper.Pi / 24f;
			var back = Projectile.velocity.SafeNormalize(Vector2.UnitX);
			var side = back.RotatedBy(MathHelper.PiOver2);
			for (int k = 0; k < 2; k++) {
				float wave = (float)System.Math.Sin(phase + k * MathHelper.Pi) * 22f * Width;
				Core.Visuals.InkSparks.Spawn(Projectile.Center + side * wave - back * 20f, -Projectile.velocity * 0.15f, Color.Lerp(ink, Color.White, k * 0.35f), 1.3f * DustSize, Core.Visuals.InkSparks.Motion.Float);
			}
			// nebula dust around the orb and ink pixels from its edges
			for (int i = 0; i < 3; i++) {
				var off = Main.rand.NextVector2Circular(26f, 26f) * Width;
				Core.Visuals.InkSparks.Spawn(Projectile.Center + off, -Projectile.velocity * 0.1f + off * 0.03f, Color.Lerp(ink, Color.White, Main.rand.NextFloat(0.5f)),
					Main.rand.NextFloat(0.7f, 1.1f) * DustSize);
			}
			Core.Visuals.InkPixels.Shed(Projectile.Center - side * 20f * Width, Projectile.Center + side * 20f * Width, -Projectile.velocity * 0.5f, 3, Style, ink, 30);
		}
	}
}
