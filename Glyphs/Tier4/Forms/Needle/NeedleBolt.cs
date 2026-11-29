using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Needle
{
	/// <summary>
	/// Like the vanilla PineNeedleFriendly (type 336, aiStyle 1): 2 updates per tick, flies straight 50 updates (minus a random start count up to 10 x needle index), then falls (+0.5 down per update); vanishes on the first target or block.
	/// Drawn as a thin spindle needle of varied length (<see cref="PreDraw"/>).
	/// </summary>
	public class NeedleBolt : SpellBolt
	{
		const int StraightUpdates = 50;
		const float Gravity = 0.5f;

		int updates;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.extraUpdates = 1;
			Projectile.timeLeft = 600;
		}

		protected override int BaseSize => 4;

		/// <summary>Vanilla ai[0] at start (ai[0] is taken by the color here).</summary>
		public void StartAt(int count) => updates = count;

		protected override void Steer() {
			if (++updates >= StraightUpdates) {
				updates = StraightUpdates;
				Projectile.velocity.Y += Gravity;
			}
		}

		protected override void Trail(Color ink) {
			if (!Main.rand.NextBool(3))
				return;
			Core.Visuals.InkSparks.Spawn(Projectile.Center, Vector2.Zero, Color.Lerp(ink, Color.White, 0.2f), 0.6f * DustSize, Core.Visuals.InkSparks.Motion.Float);
		}

		/// <summary>Needle length: 16-34 px, each its own; visual only.</summary>
		float length;

		float Length => length > 0f ? length : length = Main.rand.NextFloat(16f, 34f);

		static readonly System.Collections.Generic.List<Vector2> pts = new();

		/// <summary>Thin needle: a spindle pointed at both ends, with a glow and no seams: one <see cref="Core.Visuals.GlowStrip"/> ribbon along the flight axis in three passes (colored glow, body, bright middle at full brightness).</summary>
		public override bool PreDraw(ref Color lightColor) {
			var dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
			float len = Length * Width;
			var front = Projectile.Center + dir * len * 0.4f;
			pts.Clear();
			const int Points = 10;
			for (int i = 0; i < Points; i++)
				pts.Add(front - dir * len * i / (Points - 1f));
			// spindle: zero at both ends, sharper at the front
			System.Func<float, float> spindle = t => System.MathF.Pow(System.MathF.Sin(MathHelper.Pi * System.MathF.Pow(t, 0.8f)), 0.9f);
			var ink = Ink;
			var vivid = Core.Visuals.GlowStrip.Vivid(ink);
			Core.Visuals.GlowStrip.Draw(pts, t => 4.5f * Width * spindle(t) + 0.5f, ink, t => 0.5f);
			Core.Visuals.GlowStrip.Draw(pts, t => 1.8f * Width * spindle(t), vivid, t => 1f);
			Core.Visuals.GlowStrip.Draw(pts, t => 0.8f * Width * spindle(t), Color.Lerp(vivid, Color.White, 0.35f), t => 0.9f);
			return false;
		}

		public override void OnKill(int timeLeft) {
			var ink = Ink;
			for (int i = 0; i < 6; i++) {
				Core.Visuals.InkSparks.Spawn(Projectile.Center, Main.rand.NextVector2Circular(1.5f, 1.5f), ink, 0.8f, Core.Visuals.InkSparks.Motion.Float);
			}
		}
	}
}
