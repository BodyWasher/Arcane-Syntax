using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Material shaders (<see cref="InkStyle"/>) and drawing the trail ribbon with them. The trail shader is
	/// <c>Assets/FX/Shaders/Trail_&lt;Material&gt;.fx</c> (shared parts in Trail.fxh, TrailMain.fxh), compiled to .xnb by
	/// <c>python tools/fx2xnb.py</c>.
	/// Draw the ribbon only with the SpriteBatch ended and outside player drawing: a held projectile is drawn with the player,
	/// and raw triangles there crashed the game. For example, after all projectiles (<see cref="AfterProjectiles"/>).
	/// </summary>
	public static class InkMaterials
	{
		const string Folder = "ArcaneSyntax/Assets/FX/";

		static Asset<Effect>[] trails;
		static Asset<Texture2D> noise;

		/// <summary>Called after all projectiles with the SpriteBatch ended; trail ribbons are drawn here.</summary>
		public static event Action AfterProjectiles;

		internal static void Load() {
			if (Main.dedServ)
				return;
			On_Main.DrawProjectiles += DrawProjectiles;
		}

		internal static void Unload() {
			AfterProjectiles = null;
			trails = null;
			noise = null;
		}

		static void DrawProjectiles(On_Main.orig_DrawProjectiles orig, Main self) {
			orig(self);
			AfterProjectiles?.Invoke();
		}

		/// <summary>Trail shader of a material (loaded on first use, from drawing only).</summary>
		public static Effect Trail(InkStyle style) {
			trails ??= new Asset<Effect>[Enum.GetValues<InkStyle>().Length];
			int i = Math.Clamp((int)style, 0, trails.Length - 1);
			trails[i] ??= ModContent.Request<Effect>(Folder + "Shaders/Trail_" + (InkStyle)i, AssetRequestMode.ImmediateLoad);
			return trails[i].Value;
		}

		public static Texture2D Noise => (noise ??= ModContent.Request<Texture2D>(Folder + "Noise", AssetRequestMode.ImmediateLoad)).Value;

		/// <summary>
		/// Trail ribbon: vertex pairs (inner edge, tip edge) in order from head to tail. UV: x is age (0 at the blade, 1 at the
		/// tail), y is 0 inner edge, 1 tip; vertex alpha is the overall visibility. Colour and material come from the cast.
		/// </summary>
		public static void DrawTrail(VertexPositionColorTexture[] strip, int pairs, InkStyle style, Color ink, float seed,
			float lengthPx, float widthPx, float narrow = 0.5f, float fade = 0f, float steps = 6f) {
			if (pairs < 2 || Main.dedServ)
				return;
			var fx = Trail(style);
			var gd = Main.graphics.GraphicsDevice;
			var m = Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y, 0f) * Main.GameViewMatrix.TransformationMatrix
				* Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, -1, 1);
			// a shared Effect keeps its parameters between calls, so set them all
			fx.Parameters["uTransform"]?.SetValue(m);
			fx.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
			fx.Parameters["uInk"]?.SetValue(ink.ToVector3());
			fx.Parameters["uSeed"]?.SetValue(seed);
			fx.Parameters["uLength"]?.SetValue(Math.Max(1f, lengthPx));
			fx.Parameters["uWidth"]?.SetValue(Math.Max(1f, widthPx));
			fx.Parameters["uNarrow"]?.SetValue(narrow);
			fx.Parameters["uFade"]?.SetValue(fade);
			fx.Parameters["uSteps"]?.SetValue(steps);
			fx.Parameters["uNoise"]?.SetValue(Noise);
			gd.BlendState = BlendState.AlphaBlend;   // the shader outputs premultiplied color: rgb is light, a is how much it darkens the background
			gd.RasterizerState = RasterizerState.CullNone;
			gd.DepthStencilState = DepthStencilState.None;
			gd.SamplerStates[0] = SamplerState.LinearWrap;
			foreach (var pass in fx.CurrentTechnique.Passes) {
				pass.Apply();
				gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, strip, 0, pairs * 2 - 2);
			}
		}
	}

	internal class InkMaterialsSystem : ModSystem
	{
		public override void Load() => InkMaterials.Load();

		public override void Unload() => InkMaterials.Unload();
	}
}
