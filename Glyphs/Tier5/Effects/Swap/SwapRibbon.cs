using System.IO;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Swap
{
	/// <summary>Visual only: pearl silhouettes flash at both old positions and two ribbons arc toward each other (one above the straight line, one below); on arrival, a ring and sparks at both ends.
	/// ai: from A to B; body sizes are in extra.</summary>
	public class SwapRibbon : ModProjectile
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.FallingStar}";   // not drawn

		const int Fly = 14;
		const int Life = Fly + 18;
		const int Points = 26;

		Vector2 a, b, sizeA, sizeB;

		public static void Spawn(SpellCast cast, Vector2 from, Vector2 to, Vector2 sizeFrom, Vector2 sizeTo) {
			int id = Projectile.NewProjectile(cast.Source, (from + to) / 2f, Vector2.Zero, ModContent.ProjectileType<SwapRibbon>(), 0, 0f, cast.Caster.whoAmI);
			if (Main.projectile[id].ModProjectile is SwapRibbon r) {
				r.a = from;
				r.b = to;
				r.sizeA = sizeFrom;
				r.sizeB = sizeTo;
				Core.Net.SpellNet.SyncProjectile(r.Projectile);
			}
		}

		public override void SendExtraAI(BinaryWriter writer) {
			writer.WriteVector2(a);
			writer.WriteVector2(b);
			writer.WriteVector2(sizeA);
			writer.WriteVector2(sizeB);
		}

		public override void ReceiveExtraAI(BinaryReader reader) {
			a = reader.ReadVector2();
			b = reader.ReadVector2();
			sizeA = reader.ReadVector2();
			sizeB = reader.ReadVector2();
		}

		public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2000;

		public override void SetDefaults() {
			Projectile.width = 8;
			Projectile.height = 8;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Life;
		}

		int Age => Life - Projectile.timeLeft;

		public override void AI() {
			if (Age == Fly && !Main.dedServ)
				foreach (var end in new[] { a, b })
					for (int i = 0; i < 18; i++) {
						var dir = (MathHelper.TwoPi * i / 18f).ToRotationVector2();
						Core.Visuals.InkSparks.Spawn(end + dir * 8f, dir * Main.rand.NextFloat(2f, 4.5f), PearlInk.At(i / 18f), 1.1f, Core.Visuals.InkSparks.Motion.Float);
					}
			Lighting.AddLight(a, 0.4f, 0.35f, 0.5f);
			Lighting.AddLight(b, 0.4f, 0.35f, 0.5f);
		}

		/// <summary>Arc point: a quadratic curve bent by <paramref name="bend"/> across the straight line.</summary>
		static Vector2 Arc(Vector2 from, Vector2 to, float bend, float u) {
			var mid = (from + to) / 2f + (to - from).SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2) * bend;
			return Vector2.Lerp(Vector2.Lerp(from, mid, u), Vector2.Lerp(mid, to, u), u);
		}

		public override bool PreDraw(ref Color lightColor) {
			if (a == Vector2.Zero && b == Vector2.Zero)
				return false;
			int age = Age;
			float phase = PearlInk.Now(0.02f);
			float bend = MathHelper.Clamp(Vector2.Distance(a, b) * 0.35f, 30f, 140f);
			// silhouettes at the old positions: flash and fade
			float flash = 1f - MathHelper.Clamp(age / 12f, 0f, 1f);
			if (flash > 0f) {
				SoftGlow.Draw(a, PearlInk.At(phase) * (0.8f * flash), System.Math.Max(sizeA.X, sizeA.Y) * 0.9f + 8f);
				SoftGlow.Draw(b, PearlInk.At(phase + 0.5f) * (0.8f * flash), System.Math.Max(sizeB.X, sizeB.Y) * 0.9f + 8f);
			}
			// ribbons: the head travels the arc in Fly ticks, the tail follows and fades
			float head = MathHelper.Clamp(age / (float)Fly, 0f, 1f);
			head = 1f - (1f - head) * (1f - head);
			float tailFade = age < Fly ? 1f : 1f - (age - Fly) / (float)(Life - Fly);
			for (int r = 0; r < 2; r++) {
				var from = r == 0 ? a : b;
				var to = r == 0 ? b : a;
				for (int i = 0; i <= Points; i++) {
					float u = head * i / Points;
					float k = i / (float)Points;   // 0 is the tail, 1 is the head
					var p = Arc(from, to, bend, u);
					var c = PearlInk.At(phase + k * 0.6f + r * 0.5f);
					SoftGlow.Draw(p, c * (0.5f * k * tailFade), 5f + 7f * k);
				}
				if (age < Fly) {
					var tip = Arc(from, to, bend, head);
					SoftGlow.Draw(tip, Color.White * 0.9f, 7f);
					SoftGlow.Draw(tip, PearlInk.At(phase + r * 0.5f) * 0.7f, 16f);
				}
			}
			// rings on arrival
			if (age >= Fly) {
				float p = (age - Fly) / (float)(Life - Fly);
				float e = 1f - (1f - p) * (1f - p);
				SoftRing.Draw(a, PearlInk.At(phase) * (1f - p), 12f + 40f * e);
				SoftRing.Draw(b, PearlInk.At(phase + 0.5f) * (1f - p), 12f + 40f * e);
			}
			return false;
		}
	}
}
