using System;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Boulder
{
	/// <summary>
	/// Heavy: bounces off the floor (weaker each time), rolls with slight friction, spins with its speed. A wall hits the block and ends it; when it stops it triggers in place.
	/// Drawn as a pixel rock with a crack and a glow in the spell color.
	/// </summary>
	public class BoulderBolt : SpellBolt
	{
		const float Gravity = 0.35f;
		const float MaxFall = 14f;
		const float Friction = 0.995f;
		const float StopSpeed = 0.4f;
		const int Cell = 2;
		const int RadiusCells = 7;

		float spin;
		int slowTicks;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.timeLeft = 300;
		}

		protected override int BaseSize => 26;

		protected override int BasePierce => 8;

		protected override void Steer() {
			if (Projectile.velocity.Y < MaxFall)
				Projectile.velocity.Y += Gravity;
			Projectile.velocity.X *= Friction;
			spin += Projectile.velocity.X / (RadiusCells * Cell);
			if (Math.Abs(Projectile.velocity.X) < StopSpeed && Math.Abs(Projectile.velocity.Y) < 1f) {
				if (++slowTicks > 20) {
					EndFlight();
					Projectile.Kill();
				}
			}
			else {
				slowTicks = 0;
			}
		}

		public override bool OnTileCollide(Vector2 oldVelocity) {
			if (TryBounce(oldVelocity))
				return false;
			if (Projectile.velocity.X != oldVelocity.X && Math.Abs(oldVelocity.X) > 1f) {
				ImpactTile(oldVelocity);   // hit a wall
				return true;
			}
			if (Projectile.velocity.Y != oldVelocity.Y) {
				Projectile.velocity.Y = oldVelocity.Y > 2f ? -oldVelocity.Y * 0.35f : 0f;   // floor: bounce and keep rolling
				if (oldVelocity.Y > 4f)
					SoundEngine.PlaySound(SoundID.Dig with { Volume = 0.4f, Pitch = -0.4f }, Projectile.Center);
			}
			return false;
		}

		protected override void Trail(Color ink) {
			if (Main.rand.NextBool(4)) {
				var d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Stone, 0f, 0f, 0, default, 0.9f);
				d.velocity *= 0.3f;
			}
			Lighting.AddLight(Projectile.Center, ink.ToVector3() * 0.6f);
		}

		/// <summary>Grey pixel-art boulder (16x16, drawn x2) tinted in the spell color, like the Slash blade.</summary>
		const string StoneArt = "ArcaneSyntax/Glyphs/Tier4/Forms/Boulder/BoulderStone";

		public override bool PreDraw(ref Color lightColor) {
			var ink = Ink;
			// stronger glow with a white core and a double halo
			SoftGlow.Draw(Projectile.Center, ink * 0.8f, 40f * GlowWidth);
			SoftGlow.Draw(Projectile.Center, Color.Lerp(ink, Color.White, 0.5f) * 0.35f, 18f * GlowWidth);
			InkSprite.Draw(StoneArt, Projectile.Center, ink, spin, Cell * Width, halo: 0.9f);
			return false;
		}
	}
}
