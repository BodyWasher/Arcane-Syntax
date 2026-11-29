using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Glowing ribbon along points: normals from neighbours, half width from a profile, the <c>BoltLine.png</c>
	/// stroke texture along it, colour by the grey-texture recipe (<c>OrbitalBolt.fx</c>). Two passes: a wide colour-only glow
	/// and a body with a white middle. Used by Singularity and Star Shower trails. Call with <c>Main.spriteBatch</c> begun
	/// (view matrix); it is left begun.
	/// </summary>
	public static class Ribbons
	{
		static Asset<Effect> fx;
		static Asset<Texture2D> line;
		static readonly VertexPositionColorTexture[] strip = new VertexPositionColorTexture[128];

		static Matrix Transform => Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y, 0f) * Main.GameViewMatrix.TransformationMatrix
			* Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, -1, 1);

		static int Build(IReadOnlyList<Vector2> pts, Func<float, float> width, float alpha) {
			int n = Math.Min(pts.Count, strip.Length / 2);
			if (n < 2)
				return 0;
			float walked = 0f;
			for (int i = 0; i < n; i++) {
				if (i > 0)
					walked += Vector2.Distance(pts[i - 1], pts[i]);
				float t = i / (float)(n - 1);
				var dir = (pts[Math.Min(n - 1, i + 1)] - pts[Math.Max(0, i - 1)]).SafeNormalize(Vector2.UnitX);
				var nrm = dir.RotatedBy(MathHelper.PiOver2);
				float w = width(t);
				var col = Color.White * alpha;
				float u = walked / 256f;
				strip[2 * i] = new VertexPositionColorTexture(new Vector3(pts[i] + nrm * w, 0f), col, new Vector2(u, 0f));
				strip[2 * i + 1] = new VertexPositionColorTexture(new Vector3(pts[i] - nrm * w, 0f), col, new Vector2(u, 1f));
			}
			return n;
		}

		/// <summary>
		/// Ribbon along <paramref name="pts"/> (first point is the head): <paramref name="width"/>(t) is the half width, t = 0 at the head;
		/// <paramref name="glow"/> is how many times wider the glow pass is; <paramref name="scroll"/> shifts the texture along.
		/// </summary>
		public static void Draw(IReadOnlyList<Vector2> pts, Func<float, float> width, Color ink, float alpha, float scroll, float glow = 2.4f) {
			if (pts == null || pts.Count < 2 || alpha <= 0f || Main.dedServ)
				return;
			fx ??= ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/OrbitalBolt", AssetRequestMode.ImmediateLoad);
			line ??= ModContent.Request<Texture2D>("ArcaneSyntax/Assets/FX/BoltLine", AssetRequestMode.ImmediateLoad);
			var effect = fx.Value;
			var sb = Main.spriteBatch;
			sb.End();
			var gd = Main.graphics.GraphicsDevice;
			gd.BlendState = BlendState.AlphaBlend;   // the shader outputs light with zero alpha, so it adds
			gd.RasterizerState = RasterizerState.CullNone;
			gd.DepthStencilState = DepthStencilState.None;
			effect.Parameters["uTransform"]?.SetValue(Transform);
			effect.Parameters["uTime"]?.SetValue(scroll);
			effect.Parameters["uAlongTiles"]?.SetValue(1f);
			effect.Parameters["uInk"]?.SetValue(ink.ToVector3());
			effect.Parameters["uLine"]?.SetValue(line.Value);
			for (int pass = 0; pass < 2; pass++) {
				int pairs = Build(pts, pass == 0 ? t => width(t) * glow : width, alpha * (pass == 0 ? 0.55f : 1f));
				if (pairs < 2)
					break;
				effect.Parameters["uWhite"]?.SetValue(pass == 0 ? 0f : 1f);
				effect.Parameters["uGain"]?.SetValue(pass == 0 ? 1.2f : 2f);
				foreach (var p in effect.CurrentTechnique.Passes) {
					p.Apply();
					gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, strip, 0, pairs * 2 - 2);
				}
			}
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
		}

		public static void Unload() {
			fx = null;
			line = null;
		}
	}

	internal class RibbonsSystem : ModSystem
	{
		public override void Unload() => Ribbons.Unload();
	}
}
