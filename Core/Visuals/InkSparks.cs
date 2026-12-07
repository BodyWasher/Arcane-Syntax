using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Ink sparks: a spinning cross from the vanilla dust sheet (the rainbow dust frame), own colour, additive, shrinking every
	/// tick and gone below 0.15. A separate list instead of vanilla dust: vanilla refuses new dust at random (up to 3 of 4)
	/// once half of <c>Main.maxDustToDraw</c> is used, which also drops with "Auto" graphics quality, and mass spells lost
	/// their trails. The cap follows the visuals preset (<see cref="VisualsConfig"/>; the default has none and the list grows).
	/// Motion is <see cref="Motion"/>. Drawn right after vanilla dust. Local to this client.
	/// </summary>
	public class InkSparks : ModSystem
	{
		/// <summary>
		/// How a spark moves. Float: drifts, slows x0.92. Fall: falls slightly. Burst: slows fast x0.86, gone in 1/3 s. Drip:
		/// falls, flickers, gone in 1/2 s. Rise: long-lived (about 1-1.5 s), accelerates upward swaying, flies away.
		/// </summary>
		public enum Motion : byte { Float, Fall, Burst, Drip, Rise }

		struct S
		{
			public Vector2 Pos, Vel;
			public float Scale, Rot;
			public Motion Motion;
			public bool Glow;
			public byte Frame;
			public Color Color;
		}

		const float Vanish = 0.15f;
		static S[] all = new S[4096];   // no cap: doubles when full
		static int count;

		public override void Load() {
			if (!Main.dedServ)
				On_Main.DrawDust += DrawAfterDust;
		}

		public override void OnWorldUnload() => count = 0;

		/// <summary>Spark at <paramref name="at"/> with velocity <paramref name="vel"/>; <paramref name="glow"/> adds a faint halo.</summary>
		public static void Spawn(Vector2 at, Vector2 vel, Color color, float scale, Motion motion = Motion.Float, bool glow = false) {
			Net.FxMirror.Spark(at, vel, color, scale, motion, glow);
			if (Main.dedServ || Main.gamePaused)
				return;
			int cap = VisualsConfig.SparkCap;   // by visuals preset: 0 means no cap
			if (cap > 0 && count >= cap) {
				int i = Main.rand.Next(count);
				all[i] = all[--count];
			}
			if (count >= all.Length)
				Array.Resize(ref all, all.Length * 2);
			all[count++] = new S { Pos = at, Vel = vel, Color = color, Scale = scale, Motion = motion, Glow = glow, Rot = Main.rand.NextFloat(MathHelper.TwoPi), Frame = (byte)Main.rand.Next(3) };
		}

		/// <summary>Spark at a random point of the rectangle (like Dust.NewDust): velocity <paramref name="speed"/> plus a spread of +-<paramref name="jitter"/>.</summary>
		public static void SpawnIn(Vector2 topLeft, int width, int height, Vector2 speed, Color color, float scale, Motion motion = Motion.Float, float jitter = 2f) {
			var at = topLeft + new Vector2(Main.rand.NextFloat(width), Main.rand.NextFloat(height));
			Spawn(at, speed + new Vector2(Main.rand.NextFloat(-jitter, jitter), Main.rand.NextFloat(-jitter, jitter)), color, scale, motion);
		}

		/// <summary>
		/// Raises the vanilla dust limit to the maximum: "Auto" graphics quality cuts <c>Main.maxDustToDraw</c> to 1000-6000. More
		/// than 6000 is unsafe: the <c>Main.dust</c> array is fixed-size and drawing would run past its end. The random refusals of
		/// new dust after half the limit stay (they are inside Dust.NewDust).
		/// </summary>
		public override void PreUpdateDusts() {
			if (VisualsConfig.Current == VisualPreset.ArcaneSyntax)
				Main.maxDustToDraw = 6000;   // on weak presets vanilla decides
		}

		public override void PostUpdateDusts() {
			for (int i = count - 1; i >= 0; i--) {
				ref S s = ref all[i];
				s.Pos += s.Vel;
				float shrink = 0.035f;
				switch (s.Motion) {
					case Motion.Float:
						s.Vel *= 0.92f;
						break;
					case Motion.Fall:
						s.Vel.Y += 0.08f;
						s.Vel.X *= 0.97f;
						break;
					case Motion.Burst:
						s.Vel *= 0.86f;
						shrink = 0.06f;
						break;
					case Motion.Drip:
						s.Vel.Y += 0.12f;
						s.Vel.X *= 0.95f;
						shrink = 0.025f;
						break;
					case Motion.Rise:
						s.Vel.X = s.Vel.X * 0.96f + System.MathF.Sin(s.Rot * 3f) * 0.02f;
						s.Vel.Y = System.Math.Max(s.Vel.Y * 0.97f - 0.035f, -3f);
						shrink = 0.007f;
						break;
				}
				// Rise sways with sin(Rot): spun by the signed speed, Rot stalls where Vel.X = -1/3 and every long-lived spark drifts left
				s.Rot += (s.Motion == Motion.Rise ? System.MathF.Abs(s.Vel.X) : s.Vel.X) * 0.06f + 0.02f;
				s.Scale -= shrink;
				if (s.Scale < Vanish) {
					all[i] = all[--count];
					continue;
				}
				if ((i & 3) == 0)
					Lighting.AddLight(s.Pos, s.Color.ToVector3() * 0.25f * s.Scale);
			}
		}

		static void DrawAfterDust(On_Main.orig_DrawDust orig, Main self) {
			orig(self);
			if (count == 0)
				return;
			var tex = TextureAssets.Dust.Value;
			var sb = Main.spriteBatch;
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			var view = new Rectangle((int)Main.screenPosition.X - 16, (int)Main.screenPosition.Y - 16, Main.screenWidth + 32, Main.screenHeight + 32);
			for (int i = 0; i < count; i++) {
				ref S s = ref all[i];
				if (!view.Contains((int)s.Pos.X, (int)s.Pos.Y))
					continue;
				// the rainbow dust frame in the vanilla dust sheet: column type % 100, row type / 100
				var frame = new Rectangle(DustID.RainbowMk2 % 100 * 10, DustID.RainbowMk2 / 100 * 30 + s.Frame * 10, 8, 8);
				// faint halo under the cross
				if (s.Glow)
					SoftGlow.Draw(s.Pos, s.Color * (0.3f * System.Math.Min(1f, s.Scale)), 10f * s.Scale);
				var c = s.Color;
				if (s.Motion == Motion.Drip && Main.rand.NextBool(4))
					c *= 0.45f;   // drip flicker
				c.A = 0;   // additive
				sb.Draw(tex, s.Pos - Main.screenPosition, frame, c, s.Rot, new Vector2(4f), s.Scale, SpriteEffects.None, 0f);
			}
			sb.End();
		}
	}
}
