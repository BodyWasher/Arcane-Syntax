using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace ArcaneSyntax.Glyphs.Tier3.Forms.Boomerang
{
	/// <summary>
	/// Flies, slows, and after ~0.6 s (or on its last hit, or at a wall) turns back to the owner. Moves 2 steps per tick (extraUpdates) so it does not skip blocks; counters are in steps.
	/// State in ai[2] (0 out, 1 back) so other clients see the turn. Without Pierce it turns on the first target. It returns through blocks hitting everything; targets hit on the way out can be hit again only after <see cref="ReturnRehitTicks"/>. Reaching the owner removes it.
	/// </summary>
	public class BoomerangBolt : SpellBolt
	{
		const int OutSteps = 72;   // 0.6 s at 2 steps per tick
		const float ReturnSpeed = 14f;   // per step

		int age;
		float spin;   // own rotation: the base AI sets rotation from velocity

		/// <summary>Boomerang pixels (12x10, a cell is 2 world px): a "&lt;" corner.</summary>
		static readonly string[] Shape = {
			"........###.",
			"......#####.",
			"....#####...",
			"..#####.....",
			"####........",
			"####........",
			"..#####.....",
			"....#####...",
			"......#####.",
			"........###.",
		};
		const int Cell = 2;

		bool Returning => Projectile.ai[2] >= 1f;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.extraUpdates = 1;
			Projectile.timeLeft = 600;
		}

		protected override int BaseSize => 14;

		protected override bool TriggersAtEnd => false;   // returns to the player; does not trigger at a point

		/// <summary>Cooldown for re-hitting a creature on the way back (~1/3 s, like vanilla boomerangs with local immunity). On the way out each target is hit once.</summary>
		const int ReturnRehitTicks = 20;

		protected override int RehitCooldown => Returning ? ReturnRehitTicks : 0;

		protected override void Steer() {
			spin += 0.32f;
			if (!Returning) {
				Projectile.velocity *= 0.9875f;
				if (++age >= OutSteps)
					StartReturn();
				return;
			}
			var owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			var toOwner = owner.Center - Projectile.Center;
			if (toOwner.Length() < 24f) {
				Projectile.active = false;   // returned: no hit
				return;
			}
			var desired = toOwner.SafeNormalize(Vector2.Zero) * ReturnSpeed * SpeedMultiplier;
			Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, 0.065f);
		}

		protected override void OnLastHit() {
			if (!Returning)
				StartReturn();
		}

		void StartReturn() {
			Projectile.ai[2] = 1f;
			Projectile.tileCollide = false;
			Projectile.netUpdate = true;
		}

		/// <summary>Glowing boomerang in the spell color: soft glow, dark outline, light body; spins.</summary>
		public override bool PreDraw(ref Color lightColor) {
			var ink = Ink;
			float w = Width;
			SoftGlow.Draw(Projectile.Center, ink * 0.7f, 22f * GlowWidth);
			var outline = Color.Lerp(ink, Color.Black, 0.55f);
			var body = Color.Lerp(ink, Color.White, 0.45f);
			DrawShape(outline, 1.5f * w);
			DrawShape(body, 1f * w);
			return false;
		}

		void DrawShape(Color color, float grow) {
			float cell = Cell * Width;
			var center = new Vector2(Shape[0].Length, Shape.Length) / 2f;
			for (int y = 0; y < Shape.Length; y++)
				for (int x = 0; x < Shape[y].Length; x++) {
					if (Shape[y][x] != '#')
						continue;
					var local = (new Vector2(x + 0.5f, y + 0.5f) - center) * cell;
					var pos = Projectile.Center + local.RotatedBy(spin) - Main.screenPosition;
					float size = cell + grow;
					Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, pos, new Rectangle(0, 0, 1, 1), color, spin,
						new Vector2(0.5f, 0.5f), new Vector2(size, size), SpriteEffects.None);
				}
		}

		public override bool OnTileCollide(Vector2 oldVelocity) {
			if (TryBounce(oldVelocity))
				return false;
			ImpactTile(oldVelocity);
			StartReturn();
			return false;
		}
	}
}
