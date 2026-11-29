using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// A solid glowing ribbon along points: one mesh with averaged normals at bends, no seams,
	/// soft falloff across, additive. Width and brightness are functions of t (0 at the first point, 1 at the last).
	/// Call with <c>Main.spriteBatch</c> begun (view matrix); it is left begun.
	/// </summary>
	public static class GlowStrip
	{
		static readonly VertexPositionColorTexture[] mesh = new VertexPositionColorTexture[128];
		static BasicEffect basic;
		static Texture2D profile;

		/// <summary>Cross profile, 1x64: alpha falls softly from the middle to the edges.</summary>
		static Texture2D Profile {
			get {
				if (profile == null || profile.IsDisposed) {
					var data = new Color[64];
					for (int i = 0; i < 64; i++) {
						float d = Math.Abs((i + 0.5f) / 64f * 2f - 1f);
						data[i] = new Color(255, 255, 255, (int)(MathF.Pow(1f - d, 1.8f) * 255));
					}
					profile = new Texture2D(Main.graphics.GraphicsDevice, 1, 64);
					profile.SetData(data);
				}
				return profile;
			}
		}

		/// <summary>The same hue at full brightness (brightest channel = 1), not white.</summary>
		public static Color Vivid(Color ink) {
			var v = ink.ToVector3();
			float peak = Math.Max(0.001f, Math.Max(v.X, Math.Max(v.Y, v.Z)));
			return new Color(v / peak);
		}

		/// <summary>Ribbon along <paramref name="pts"/>: <paramref name="half"/>(t) is the half width, <paramref name="bright"/>(t) the brightness 0..1.</summary>
		public static void Draw(IReadOnlyList<Vector2> pts, Func<float, float> half, Color color, Func<float, float> bright) {
			if (pts == null || pts.Count < 2 || Main.dedServ)
				return;
			int n = Math.Min(pts.Count, mesh.Length / 2);
			float total = 0f;
			for (int i = 1; i < n; i++)
				total += Vector2.Distance(pts[i - 1], pts[i]);
			if (total < 0.5f)
				return;
			float walked = 0f;
			for (int i = 0; i < n; i++) {
				if (i > 0)
					walked += Vector2.Distance(pts[i - 1], pts[i]);
				float t = walked / total;
				var dir = (pts[Math.Max(0, i - 1)] - pts[Math.Min(n - 1, i + 1)]).SafeNormalize(Vector2.UnitX);
				var nrm = dir.RotatedBy(MathHelper.PiOver2);
				float w = half(t);
				var c = color * MathHelper.Clamp(bright(t), 0f, 1f);
				mesh[2 * i] = new VertexPositionColorTexture(new Vector3(pts[i] + nrm * w, 0f), c, new Vector2(0.5f, 0f));
				mesh[2 * i + 1] = new VertexPositionColorTexture(new Vector3(pts[i] - nrm * w, 0f), c, new Vector2(0.5f, 1f));
			}
			var sb = Main.spriteBatch;
			sb.End();
			var gd = Main.graphics.GraphicsDevice;
			if (basic == null || basic.IsDisposed)
				basic = new BasicEffect(gd) { VertexColorEnabled = true, TextureEnabled = true };
			basic.Texture = Profile;
			basic.World = Matrix.Identity;
			basic.View = Matrix.Identity;
			basic.Projection = Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y, 0f) * Main.GameViewMatrix.TransformationMatrix
				* Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, -1, 1);
			gd.BlendState = BlendState.Additive;
			gd.RasterizerState = RasterizerState.CullNone;
			gd.DepthStencilState = DepthStencilState.None;
			gd.SamplerStates[0] = SamplerState.LinearClamp;
			foreach (var p in basic.CurrentTechnique.Passes) {
				p.Apply();
				gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, mesh, 0, n * 2 - 2);
			}
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
		}

		internal static void Unload() {
			var b = basic;
			var t = profile;
			basic = null;
			profile = null;
			Main.QueueMainThreadAction(() => {
				b?.Dispose();
				t?.Dispose();
			});
		}
	}

	internal class GlowStripSystem : ModSystem
	{
		public override void Unload() => GlowStrip.Unload();
	}
}
