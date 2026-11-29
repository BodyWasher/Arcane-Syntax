using System;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.GameContent;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Flamethrower
{
	/// <summary>
	/// Flame tongue: a magic version of the vanilla Elf Melter flame (Flames, type 85, AI 193 with ai[0] = 1, drawn like Main.DrawProj_Flamethrower). As in vanilla:
	/// - flies at constant speed for ~83% of its life, then slows (x0.95 per tick);
	/// - the hitbox is small (for blocks), the damaging cloud grows from 26 to 86 px over the life and only hits in line of sight;
	/// - a wall does not remove it: it stops there and burns out;
	/// - drawn with the vanilla flame texture: a tail of 6 copies rotating in different directions, color ramp transparent, bright, light, mid, smoke, transparent; the frame animates in the second half.
	/// Colors follow the spell color instead of vanilla blue.
	/// </summary>
	public class FlameBolt : SpellBolt
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.Flames}";

		/// <summary>Life in updates, as in vanilla (3 updates per tick: 24 ticks).</summary>
		const int Life = 72;

		/// <summary>Share of life at full speed (vanilla 60 of 72).</summary>
		const float FullSpeedPart = 60f / 72f;

		/// <summary>How far the cloud extends beyond the hitbox on each side at the start and end of life (x Radius): vanilla 10 to 40.</summary>
		const float GrowFrom = 10f, GrowTo = 40f;

		/// <summary>Vanilla final cloud size, for the drawing scale.</summary>
		const float VanillaEndSize = 86f;

		const int Frames = 7;

		int age;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.timeLeft = Life;
			Projectile.extraUpdates = 2;   // as the vanilla flame
		}

		protected override int BaseSize => 6;

		protected override int BasePierce => 1000;

		protected override bool TriggersAtEnd => false;

		/// <summary>0 to 1 over the life.</summary>
		float Progress => MathHelper.Clamp(age / (float)Life, 0f, 1f);

		protected override void Steer() {
			age++;
			if (age >= Life * FullSpeedPart)
				Projectile.velocity *= 0.95f;
		}

		protected override bool Touches(Rectangle target) {
			int grow = (int)(MathHelper.Lerp(GrowFrom, GrowTo, Progress) * Width);
			var area = Projectile.Hitbox;
			area.Inflate(grow, grow);
			return area.Intersects(target) && Collision.CanHit(Projectile.Center, 0, 0, target.Center.ToVector2(), 0, 0);
		}

		bool hitWall;

		/// <summary>Like the vanilla flame it stops at a wall and burns out there; unlike vanilla, the first time it hits the block with the chain, so Flamethrower digs. One wall hit per flame.</summary>
		public override bool OnTileCollide(Vector2 oldVelocity) {
			if (TryBounce(oldVelocity))
				return false;   // Bounce: the flame ricochets off walls
			if (!hitWall) {
				hitWall = true;
				ImpactTile(oldVelocity);
			}
			Projectile.velocity = oldVelocity * 0.95f;
			Projectile.position -= Projectile.velocity;
			return false;
		}

		/// <summary>Sparks in the spell color across the cloud (vanilla: ice torch dust, 25% per update).</summary>
		protected override void Trail(Color ink) {
			if (Main.rand.NextFloat() >= 0.25f)
				return;   // vanilla 25% per update
			float spread = 60f * Utils.Remap(Progress, 0f, 1f, 0.5f, 1f) * Width;
			Core.Visuals.InkSparks.Spawn(Projectile.Center + Main.rand.NextVector2Circular(spread, spread), (Projectile.velocity * 0.2f) * 1.2f, Color.Lerp(ink, Color.White, 0.3f) * 0.61f, Main.rand.NextBool(4) ? 1.6f : 1f, Core.Visuals.InkSparks.Motion.Float);
		}

		public override bool PreDraw(ref Color lightColor) {
			Main.instance.LoadProjectile(ProjectileID.Flames);
			var tex = TextureAssets.Projectile[ProjectileID.Flames].Value;
			var ink = Ink;
			float p = Progress;
			if (p >= 1f)
				return false;

			// vanilla palette recolored to the spell color (vanilla alpha: translucent glow)
			var bright = WithAlpha(ink, 200);
			var light = WithAlpha(Color.Lerp(ink, Color.White, 0.6f), 70);
			var middle = WithAlpha(Color.Lerp(ink, Color.White, 0.25f), 100);
			var smoke = WithAlpha(Color.Lerp(ink, Color.Black, 0.55f), 100);
			Color color =
				p < 0.1f ? Color.Lerp(Color.Transparent, bright, p / 0.1f) :
				p < 0.2f ? Color.Lerp(bright, light, (p - 0.1f) / 0.1f) :
				p < 0.35f ? light :
				p < 0.7f ? Color.Lerp(light, middle, (p - 0.35f) / 0.35f) :
				p < 0.85f ? Color.Lerp(middle, smoke, (p - 0.7f) / 0.15f) :
				Color.Lerp(smoke, Color.Transparent, (p - 0.85f) / 0.15f);

			float fadeOut = Utils.Remap(age, Life * FullSpeedPart, Life, 1f, 0f);
			// vanilla tail: up to 20 updates of velocity back
			float back = TailUpdates(Math.Min(age, 20f));   // after a bounce: not into the wall
			float scale = Utils.Remap(p, 0.2f, 0.5f, 0.25f, 1f) * (2f * GrowTo + BaseSize) / VanillaEndSize * Width;
			var frame = tex.Frame(1, Frames, 0, (int)Utils.Remap(p, 0.5f, 1f, 3f, 5f));
			var origin = frame.Size() / 2f;
			float step = age > Life * 50f / 72f ? 0.175f : 0.2f;   // vanilla "localAI > 60 - 10"
			float time = Main.GlobalTimeWrappedHourly;

			for (float k = 1f; k >= 0f; k -= step) {
				float strength = (1f - k) * Utils.Remap(p, 0f, 0.2f, 0f, 1f);
				var pos = Projectile.Center - Main.screenPosition - Projectile.velocity * back * k;
				var c = color * strength * fadeOut;
				float turn = 1f / step * (k + 1f);
				float rotA = Projectile.rotation + k * MathHelper.PiOver2 + time * turn * 2f;
				float rotB = Projectile.rotation - k * MathHelper.PiOver2 - time * turn * 2f;
				Main.EntitySpriteDraw(tex, pos - Projectile.velocity * back * step * 0.5f, frame, c * 0.25f, rotA + MathHelper.PiOver4, origin, scale, SpriteEffects.None);
				Main.EntitySpriteDraw(tex, pos, frame, c, rotB, origin, scale, SpriteEffects.None);
			}
			return false;
		}

		static Color WithAlpha(Color c, byte a) {
			c.A = a;
			return c;
		}
	}
}
