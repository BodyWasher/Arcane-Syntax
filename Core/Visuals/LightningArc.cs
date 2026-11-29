using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Lightning arc (visual only, no damage): a polyline from the hit to the target, white core and blue glow, re-bent every
	/// 3 ticks, gone in 0.2 s. Always "electric" colour, not the spell's. A projectile so other players see it; at most
	/// <see cref="MaxOnScreen"/> arcs on screen.
	/// </summary>
	public class LightningArc : ModProjectile
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.WoodenArrowFriendly}";

		public const int MaxOnScreen = 16;
		const int Life = 12;

		static readonly Color Glow = new(80, 125, 255);
		static readonly Color Mid = new(160, 195, 255);

		Vector2[] points;   // created in AI: each arc has its own array

		Vector2 Target => new(Projectile.ai[0], Projectile.ai[1]);

		public static void Spawn(IEntitySource source, int owner, Vector2 from, Vector2 to) {
			int type = ModContent.ProjectileType<LightningArc>();
			int count = 0;
			foreach (var p in Main.ActiveProjectiles)
				if (p.type == type && ++count >= MaxOnScreen)
					return;
			Projectile.NewProjectile(source, from, Vector2.Zero, type, 0, 0f, owner, to.X, to.Y);
		}

		public override void SetDefaults() {
			Projectile.width = 4;
			Projectile.height = 4;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Life;
		}

		public override bool ShouldUpdatePosition() => false;

		public override void AI() {
			if (points == null) {
				for (int i = 0; i < 8; i++) {
					var d = Dust.NewDustPerfect(Target, DustID.Electric, Main.rand.NextVector2Circular(2.5f, 2.5f), 0, default, 0.8f);
					d.noGravity = true;
				}
			}
			if (points == null || Projectile.timeLeft % 3 == 0)
				points = Bend(Projectile.Center, Target);
			Lighting.AddLight((Projectile.Center + Target) / 2f, Glow.ToVector3() * 0.6f);
		}

		/// <summary>Polyline: segment midpoints are offset sideways, each pass half as strong.</summary>
		static Vector2[] Bend(Vector2 a, Vector2 b) {
			var pts = new System.Collections.Generic.List<Vector2> { a, b };
			float spread = Vector2.Distance(a, b) * 0.18f;
			for (int k = 0; k < 4; k++) {
				var next = new System.Collections.Generic.List<Vector2> { pts[0] };
				for (int i = 0; i < pts.Count - 1; i++) {
					var p = pts[i];
					var q = pts[i + 1];
					var normal = (q - p).RotatedBy(MathHelper.PiOver2).SafeNormalize(Vector2.Zero);
					next.Add((p + q) / 2f + normal * Main.rand.NextFloat(-spread, spread));
					next.Add(q);
				}
				pts = next;
				spread *= 0.5f;
			}
			return pts.ToArray();
		}

		public override bool PreDraw(ref Color lightColor) {
			if (points == null)
				return false;
			float fade = Projectile.timeLeft / (float)Life;
			Line(Glow * (0.35f * fade), 7f);
			Line(Mid * (0.8f * fade), 3f);
			Line(Color.White * fade, 1.3f);
			return false;
		}

		void Line(Color color, float width) {
			for (int i = 0; i < points.Length - 1; i++) {
				var from = points[i];
				var d = points[i + 1] - from;
				Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, from - Main.screenPosition, new Rectangle(0, 0, 1, 1),
					color, d.ToRotation(), new Vector2(0f, 0.5f), new Vector2(d.Length() + 1f, width), SpriteEffects.None);
			}
		}
	}
}
