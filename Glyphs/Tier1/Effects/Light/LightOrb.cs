using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Light
{
	/// <summary>Light orb. ai[0] = 1 follows the owner; ai[1] is brightness.</summary>
	public class LightOrb : ModProjectile
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.WoodenArrowFriendly}";

		static readonly Color Warm = new(255, 225, 150);

		public override void SetDefaults() {
			Projectile.width = 12;
			Projectile.height = 12;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.timeLeft = 60 * 40;
			Projectile.penetrate = -1;
		}

		public override void AI() {
			bool follow = Projectile.ai[0] == 1f;
			float strength = Projectile.ai[1];
			if (follow) {
				var owner = Main.player[Projectile.owner];
				if (!owner.active || owner.dead) {
					Projectile.Kill();
					return;
				}
				var target = owner.Center + new Vector2(-owner.direction * 22f, -38f);
				// soft spring, no teleport
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, (target - Projectile.Center) * 0.12f, 0.25f);
			}
			else {
				Projectile.velocity *= 0.9f;
			}

			float fade = Utils.GetLerpValue(0f, 40f, Projectile.timeLeft, true);
			float pulse = 1f + 0.08f * (float)System.Math.Sin(Main.GameUpdateCount * 0.1f);
			Lighting.AddLight(Projectile.Center, Warm.ToVector3() * strength * fade * pulse);
			if (Main.rand.NextBool(4)) {
				Core.Visuals.InkSparks.Spawn(Projectile.Center + Main.rand.NextVector2Circular(5f, 5f), new Vector2(0f, -0.4f), Warm, 0.8f * fade, Core.Visuals.InkSparks.Motion.Float);
			}
		}

		public override bool PreDraw(ref Color lightColor) {
			float fade = Utils.GetLerpValue(0f, 40f, Projectile.timeLeft, true);
			float pulse = 1f + 0.1f * (float)System.Math.Sin(Main.GameUpdateCount * 0.1f);
			SoftGlow.Draw(Projectile.Center, Warm * 0.45f * fade, 26f * pulse);
			SoftGlow.Draw(Projectile.Center, Color.Lerp(Warm, Color.White, 0.6f) * fade, 8f * pulse);
			return false;
		}
	}
}
