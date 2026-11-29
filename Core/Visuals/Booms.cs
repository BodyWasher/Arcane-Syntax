using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Force strokes for Push, Launch, Plummet and Pull: <see cref="Ring"/> (a sound-barrier ring across the motion),
	/// <see cref="Trail"/> (three soft streaks behind a moved creature) and <see cref="Impact"/> (a surface hit).
	/// Drawn right after dust with plain strokes. Client only.
	/// </summary>
	public class Booms : ModSystem
	{
		struct RingFx { public Vector2 At; public float Width, Rot; public int Age, Life; public Color Ink; }
		struct FollowFx { public Entity Who; public Vector2 Last, Move; public int Left; public float Width; public Color Ink; }
		struct ImpactFx { public Vector2 At; public float Width; public int Age; public Color Ink; }

		const int ImpactLife = 16;
		static readonly List<RingFx> rings = new();
		static readonly List<FollowFx> follows = new();
		static readonly List<ImpactFx> impacts = new();

		public override void Load() {
			if (Main.dedServ)
				return;
			On_Main.DrawDust += DrawAfterDust;
			On_Main.DrawNPCs += DrawTrailsBehind;
		}

		public override void OnWorldUnload() => Clear();

		public override void Unload() => Clear();

		static void Clear() {
			rings.Clear();
			follows.Clear();
			impacts.Clear();
		}

		/// <summary>Ring across <paramref name="dir"/> (the motion direction), <paramref name="width"/> px wide.</summary>
		public static void Ring(Vector2 at, Vector2 dir, float width, Color ink, int life = 10) {
			Net.FxMirror.Ring(at, dir, width, ink, life);
			if (Main.dedServ)
				return;
			rings.Add(new RingFx { At = at, Width = width, Rot = dir.ToRotation() + MathHelper.PiOver2, Life = life, Ink = ink });
		}

		/// <summary>
		/// Trail behind <paramref name="who"/>. The mover calls it every tick while it moves the target; the trail lives
		/// <paramref name="ticks"/> more ticks after the last call. Direction and length come from the per-tick step.
		/// </summary>
		public static void Trail(Entity who, Color ink, int ticks = 2) {
			if (Main.dedServ || who == null)
				return;
			for (int i = 0; i < follows.Count; i++)
				if (follows[i].Who == who) {
					var f = follows[i];
					f.Left = System.Math.Max(f.Left, ticks);
					f.Ink = ink;
					follows[i] = f;
					return;
				}
			follows.Add(new FollowFx { Who = who, Last = who.Center, Left = ticks, Width = who.width * 0.7f + 16f, Ink = ink });
		}

		/// <summary>Surface hit at <paramref name="at"/> (the creature's feet), <paramref name="width"/> wide.</summary>
		public static void Impact(Vector2 at, float width, Color ink) {
			Net.FxMirror.Impact(at, width, ink);
			if (!Main.dedServ)
				impacts.Add(new ImpactFx { At = at, Width = width, Ink = ink });
		}

		public override void PostUpdateEverything() {
			for (int i = rings.Count - 1; i >= 0; i--) {
				var r = rings[i];
				if (++r.Age >= r.Life)
					rings.RemoveAt(i);
				else
					rings[i] = r;
			}
			for (int i = impacts.Count - 1; i >= 0; i--) {
				var m = impacts[i];
				if (++m.Age >= ImpactLife)
					impacts.RemoveAt(i);
				else
					impacts[i] = m;
			}
			for (int i = follows.Count - 1; i >= 0; i--) {
				var f = follows[i];
				if (--f.Left <= 0 || !f.Who.active) {
					follows.RemoveAt(i);
					continue;
				}
				f.Move = f.Who.Center - f.Last;   // step per tick (the target may be moved without velocity)
				f.Last = f.Who.Center;
				follows[i] = f;
			}
		}

		/// <summary>Trails go behind the target, before creatures are drawn (players are drawn later); the batch is already begun.</summary>
		static void DrawTrailsBehind(On_Main.orig_DrawNPCs orig, Main self, bool behindTiles) {
			if (!behindTiles)
				foreach (var f in follows) {
					// backwards along the motion, brighter at the body, fading to the tail; longer when faster
					if (!f.Who.active || f.Move.LengthSquared() < 4f)
						continue;
					var d = f.Move.SafeNormalize(Vector2.UnitY);
					var c = f.Who.Center;
					float k = MathHelper.Clamp(f.Move.Length() / 20f, 0.35f, 1f);
					Strokes.Beam(c - d * 260f * k, c, Strokes.Light(f.Ink, 0.55f), f.Who.width * 1.1f + 16f, 200f * k, 10f);
					Strokes.Beam(c - d * 180f * k, c, Strokes.Light(Color.Lerp(f.Ink, Color.White, 0.6f), 0.7f), f.Who.width * 0.45f + 6f, 140f * k, 8f);
					Strokes.Beam(c - d * 120f * k, c, Strokes.Light(Color.White, 0.85f), 4f, 90f * k, 6f);
				}
			orig(self, behindTiles);
		}

		static void DrawAfterDust(On_Main.orig_DrawDust orig, Main self) {
			orig(self);
			if (rings.Count + impacts.Count == 0)
				return;
			var sb = Main.spriteBatch;
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			foreach (var r in rings) {
				float p = r.Age / (float)r.Life;
				float e = 1f - (1f - p) * (1f - p);
				float rx = r.Width * (0.8f + 1.1f * e);
				Strokes.Ellipse(r.At, rx * 1.05f, Strokes.Light(r.Ink, 0.2f * (1f - p)), 6f, 0.3f, rotation: r.Rot);
				Strokes.Ellipse(r.At, rx, Strokes.Light(Color.Lerp(Color.White, r.Ink, p), 0.85f * (1f - p) * (1f - p)), 1f + 2.5f * (1f - p), 0.3f, rotation: r.Rot);
			}
			foreach (var m in impacts) {
				float e = m.Age / (float)ImpactLife;
				float flash = 1f - MathHelper.Clamp(e / 0.3f, 0f, 1f);
				if (flash > 0f) {
					SoftGlow.Draw(m.At - new Vector2(0f, 10f), Color.White * (0.7f * flash), m.Width * 1.2f * (0.6f + 0.4f * flash));
					Strokes.Star(m.At - new Vector2(0f, 8f), m.Width * 1.4f * flash, m.Ink, flash);
				}
				float pillar = MathHelper.Clamp(e * 4f, 0f, 1f) * (1f - MathHelper.Clamp((e - 0.25f) / 0.5f, 0f, 1f));
				if (pillar > 0f) {
					float h = 150f * (0.4f + 0.6f * MathHelper.Clamp(e * 3f, 0f, 1f));
					Strokes.Beam(m.At - new Vector2(0f, h), m.At, Strokes.Light(m.Ink, 0.5f * pillar), m.Width * 0.9f, h * 0.75f, 10f);
					Strokes.Beam(m.At - new Vector2(0f, h * 0.7f), m.At, Strokes.Light(Color.White, 0.7f * pillar), 5f, h * 0.5f, 8f);
				}
				float w1 = 1f - (1f - e) * (1f - e) * (1f - e);
				Strokes.Ellipse(m.At, m.Width * (0.5f + 3f * w1), Strokes.Light(Color.Lerp(Color.White, m.Ink, w1), (1f - e) * (1f - e)), 1f + 5f * (1f - e));
			}
			sb.End();
		}
	}
}
