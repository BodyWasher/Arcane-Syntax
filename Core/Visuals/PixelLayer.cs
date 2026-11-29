using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>A projectile drawn through <see cref="PixelLayer"/> instead of its PreDraw.</summary>
	public interface IPixelated
	{
		/// <summary>Whether the layer is needed this frame (then PreDraw skips what goes here).</summary>
		bool UsePixelLayer { get; }

		/// <summary>Draws in world coordinates like PreDraw: Main.spriteBatch is begun (AlphaBlend, view matrix) and must stay so.</summary>
		void DrawPixelated();
	}

	/// <summary>
	/// Smooth effects (shaders, ribbons, glows) drawn as game-scale pixel art. Before the world is drawn, everything that asks
	/// for the layer is drawn into a full-size buffer, which is averaged 2x2 into a half-size one and laid over the world at x2
	/// without smoothing: <see cref="Slot.Front"/> before projectiles, <see cref="Slot.OverHero"/> after players. The camera
	/// is set to even coordinates during the render so 2x2 blocks line up with world pixels.
	/// Thin things vanish: a line under ~2 px or a glow under ~6 px disappears in the layer, so draw those the usual way.
	/// </summary>
	public class PixelLayer : ModSystem
	{
		public enum Slot { Front, OverHero }

		const int Slots = 2;
		static readonly RenderTarget2D[] full = new RenderTarget2D[Slots], half = new RenderTarget2D[Slots];
		static readonly bool[] has = new bool[Slots];
		static Vector2 shift;
		static readonly List<IPixelated> queue = new();
		static readonly List<(Slot Slot, Func<bool> Want, Action Draw)> sources = new();
		static System.Reflection.FieldInfo beginCalled;

		/// <summary>Whether the front layer is shown this frame (PreDraw checks it to avoid drawing twice).</summary>
		public static bool Active => has[(int)Slot.Front];

		/// <summary>Not a projectile: <paramref name="draw"/> draws in world coordinates itself (Main.spriteBatch not begun) when <paramref name="want"/>.</summary>
		public static void AddSource(Slot slot, Func<bool> want, Action draw) => sources.Add((slot, want, draw));

		public override void Load() {
			if (Main.dedServ)
				return;
			On_Main.CheckMonoliths += Render;
			On_Main.DrawProjectiles += DrawFront;
			On_Main.DrawPlayers_AfterProjectiles += DrawOverHero;
		}

		public override void Unload() {
			sources.Clear();
			queue.Clear();
			Main.QueueMainThreadAction(() => {
				for (int k = 0; k < Slots; k++) {
					full[k]?.Dispose();
					half[k]?.Dispose();
					full[k] = half[k] = null;
				}
			});
		}

		static void Render(On_Main.orig_CheckMonoliths orig) {
			orig();
			Array.Clear(has, 0, has.Length);
			if (Main.gameMenu || Main.dedServ)
				return;
			queue.Clear();
			foreach (var pr in Main.ActiveProjectiles)
				if (pr.ModProjectile is IPixelated p && p.UsePixelLayer)
					queue.Add(p);
			bool any = queue.Count > 0;
			foreach (var src in sources)
				any |= Wants(src.Want);
			if (!any || Main.screenWidth < 2 || Main.screenHeight < 2)
				return;

			var gd = Main.graphics.GraphicsDevice;
			var prev = gd.GetRenderTargets();
			// camera on even world coordinates: a 2x2 buffer block is one world art pixel
			var real = Main.screenPosition;
			var snapped = new Vector2(MathF.Floor(real.X / 2f) * 2f, MathF.Floor(real.Y / 2f) * 2f);
			shift = real - snapped;
			Main.screenPosition = snapped;
			try {
				for (int k = 0; k < Slots; k++) {
					var slot = (Slot)k;
					bool front = slot == Slot.Front && queue.Count > 0, mine = false;
					foreach (var src in sources)
						mine |= src.Slot == slot && Wants(src.Want);
					if (!front && !mine)
						continue;
					Begin(gd, k);
					var sb = Main.spriteBatch;
					foreach (var src in sources)
						if (src.Slot == slot && Wants(src.Want))
							Guard(src.Draw);
					if (front) {
						sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
						foreach (var p in queue)
							Guard(p.DrawPixelated);
						sb.End();
					}
					// downsample 2x2: a linear sample midway between texels averages the block (premultiplied colour averages correctly)
					gd.SetRenderTarget(half[k]);
					gd.Clear(Color.Transparent);
					sb.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
					sb.Draw(full[k], Vector2.Zero, null, Color.White, 0f, Vector2.Zero, 0.5f, SpriteEffects.None, 0);
					sb.End();
					has[k] = true;
				}
			}
			finally {
				Main.screenPosition = real;
				gd.SetRenderTargets(prev);
			}
		}

		static void Begin(GraphicsDevice gd, int k) {
			int w = Main.screenWidth, h = Main.screenHeight;
			if (full[k] == null || full[k].IsDisposed || full[k].Width != w || full[k].Height != h) {
				full[k]?.Dispose();
				half[k]?.Dispose();
				full[k] = new RenderTarget2D(gd, w, h);
				half[k] = new RenderTarget2D(gd, w / 2, h / 2);
			}
			gd.SetRenderTarget(full[k]);
			gd.Clear(Color.Transparent);
		}

		/// <summary>The source's "anything to draw?" check: an exception counts as false instead of crashing the frame.</summary>
		static bool Wants(Func<bool> want) {
			try {
				return want();
			}
			catch (Exception e) {
				ModContent.GetInstance<global::ArcaneSyntax.ArcaneSyntax>().Logger.Warn("PixelLayer: " + e.Message);
				return false;
			}
		}

		static void Guard(Action draw) {
			try {
				draw();
			}
			catch (Exception e) {
				ModContent.GetInstance<global::ArcaneSyntax.ArcaneSyntax>().Logger.Warn("PixelLayer: " + e.Message);
			}
		}

		/// <summary>Lays the layer buffer over the world (Main.spriteBatch not begun).</summary>
		static void Composite(Slot slot) {
			int k = (int)slot;
			if (!has[k] || half[k] == null || half[k].IsDisposed)
				return;
			var sb = Main.spriteBatch;
			// premultiplied: light (alpha 0) adds, solid covers
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
			// the anchor shift is in world pixels; on screen it is multiplied by the view zoom
			sb.Draw(half[k], -shift * Main.GameViewMatrix.Zoom, null, Color.White, 0f, Vector2.Zero, 2f, SpriteEffects.None, 0);
			sb.End();
		}

		static void DrawFront(On_Main.orig_DrawProjectiles orig, Main self) {
			Composite(Slot.Front);
			orig(self);
		}

		static void DrawOverHero(On_Main.orig_DrawPlayers_AfterProjectiles orig, Main self) {
			orig(self);
			if (!has[(int)Slot.OverHero])
				return;
			var sb = Main.spriteBatch;
			beginCalled ??= typeof(SpriteBatch).GetField("beginCalled", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
			bool open = beginCalled != null && (bool)beginCalled.GetValue(sb);
			if (open)
				sb.End();
			Composite(Slot.OverHero);
			if (open)
				sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.Transform);
		}
	}
}
