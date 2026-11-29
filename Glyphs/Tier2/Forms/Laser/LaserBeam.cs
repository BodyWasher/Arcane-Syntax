using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.GameContent;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Forms.Laser
{
	/// <summary>
	/// Laser beam: a spell bolt that is very fast (8 steps per tick, ~150 tiles) and drawn as a segment of the spell colour behind its head.
	/// </summary>
	public class LaserBeam : SpellBolt
	{
		const float TailLength = 180f;

		// Kinks: the firing point and every place the beam changed direction (bounce, Homing).
		// Created in Trail: a shared field initializer would be one list for all beams.
		System.Collections.Generic.List<Vector2> corners;
		Vector2 lastDir;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.extraUpdates = 7;
			Projectile.timeLeft = 168;
		}

		protected override void Trail(Color ink) {
			corners ??= new System.Collections.Generic.List<Vector2> { Projectile.Center };
			var dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
			if (lastDir != Vector2.Zero && Vector2.Dot(dir, lastDir) < 0.999f) {
				corners.Add(Projectile.Center);
				if (corners.Count > 32)
					corners.RemoveAt(0);
			}
			lastDir = dir;
			if (Main.rand.NextBool(4)) {
				Core.Visuals.InkSparks.Spawn(Projectile.Center, Vector2.Zero, ink, 0.8f, Core.Visuals.InkSparks.Motion.Float);
			}
		}

		/// <summary>Bounce: the kink is placed exactly at the wall hit, not a step later.</summary>
		public override bool OnTileCollide(Vector2 oldVelocity) {
			bool kill = base.OnTileCollide(oldVelocity);
			if (!kill && corners != null) {
				corners.Add(Projectile.Center);
				lastDir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
			}
			return kill;
		}

		/// <summary>
		/// Tail: a polyline back from the head along the kinks, total length at most <see cref="TailLength"/> (after a bounce it does not pass through the wall).
		/// One solid mesh ribbon: normals averaged at kinks and segments do not overlap, so no seams. Additive, two passes across the profile: a wide glow in the colour and a narrow center of the same colour pushed to full brightness (not white). Fades toward the tail.
		/// </summary>
		public override bool PreDraw(ref Color lightColor) {
			if (corners == null || Main.dedServ)
				return false;
			// points from the head back along the kinks
			pts.Clear();
			var to = Projectile.Center;
			pts.Add(to);
			float left = TailLength;
			for (int i = corners.Count - 1; i >= 0 && left > 0f; i--) {
				var from = corners[i];
				float length = Vector2.Distance(from, to);
				if (length < 0.5f)
					continue;
				if (length > left) {
					from = to + (from - to) * (left / length);
					length = left;
				}
				pts.Add(from);
				left -= length;
				to = from;
			}
			if (pts.Count < 2)
				return false;
			// wide colour glow and narrow center at full brightness; fades toward the tail
			var vivid = Core.Visuals.GlowStrip.Vivid(Ink);
			System.Func<float, float> fade = t => 0.15f + 0.85f * (1f - t);
			Core.Visuals.GlowStrip.Draw(pts, t => 9f * Width, Ink, t => 0.55f * fade(t));
			Core.Visuals.GlowStrip.Draw(pts, t => 3.2f * Width, vivid, fade);
			Core.Visuals.GlowStrip.Draw(pts, t => 1.4f * Width, vivid, t => 0.8f * fade(t));
			return false;
		}

		static readonly System.Collections.Generic.List<Vector2> pts = new();
	}
}
