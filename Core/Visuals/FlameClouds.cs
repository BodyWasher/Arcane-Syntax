using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>One moving contribution to a flame cloud's density field; overlapping puffs add up into one body.</summary>
	public struct FlamePuff
	{
		public Vector2 Pos, Vel;
		public float Size, Seed, Drag, Grow, Rise;
		public int Age, Life;
		public Color Ink;
		public InkStyle Style;
		public float T => Age / (float)Life;
		public float CurrentSize => Size * MathHelper.Lerp(0.55f, Grow, 1f - (1f - T) * (1f - T));
	}

	/// <summary>
	/// Density clouds of hot matter (ported from Starborn's clouds): every puff adds density and density-weighted age into a
	/// half-size float buffer, one buffer per spell colour and material; a composite pass reveals the material's ink pattern
	/// (a tile of <c>InkPixelAtlas.png</c>) through the density surface, lit by its gradient and recoloured along the spell colour. Drawn before projectiles. Client only.
	/// </summary>
	public class FlameClouds : ModSystem
	{
		static readonly List<FlamePuff> puffs = new();
		const int Cap = 700;
		const int MaxColours = 4;
		static Asset<Effect> shape, composite;
		static Asset<Texture2D> noise, atlas;
		static readonly Texture2D[] patterns = new Texture2D[16];
		static Texture2D disc;
		static readonly Dictionary<(uint, InkStyle), RenderTarget2D> targets = new();
		static readonly List<(uint, InkStyle)> drawnColours = new();
		static Vector2 origin;

		static readonly BlendState Add = new() {
			ColorSourceBlend = Blend.One, AlphaSourceBlend = Blend.One,
			ColorDestinationBlend = Blend.One, AlphaDestinationBlend = Blend.One,
		};

		public static void Spawn(FlamePuff p) {
			if (Main.dedServ || puffs.Count >= Cap)
				return;
			if (p.Drag == 0f) p.Drag = 0.92f;
			if (p.Grow == 0f) p.Grow = 1.3f;
			if (p.Life <= 0) p.Life = 20;
			if (p.Seed == 0f) p.Seed = Main.rand.NextFloat();
			p.Ink.A = 255;
			puffs.Add(p);
		}

		public override void Load() {
			if (Main.dedServ)
				return;
			On_Main.CheckMonoliths += Render;
			On_Main.DrawProjectiles += DrawLayer;
		}

		public override void Unload() {
			puffs.Clear();
			Main.QueueMainThreadAction(() => {
				foreach (var t in targets.Values) t?.Dispose();
				targets.Clear();
				disc?.Dispose();
				disc = null;
				for (int i = 0; i < patterns.Length; i++) {
					patterns[i]?.Dispose();
					patterns[i] = null;
				}
			});
		}

		public override void OnWorldUnload() => puffs.Clear();

		public override void PostUpdateDusts() {
			for (int i = puffs.Count - 1; i >= 0; i--) {
				var p = puffs[i];
				p.Pos += p.Vel;
				p.Vel *= p.Drag;
				p.Vel.Y -= p.Rise;
				if (++p.Age >= p.Life) {
					puffs.RemoveAt(i);
					continue;
				}
				if (i % 3 == 0)
					Lighting.AddLight(p.Pos, p.Ink.ToVector3() * 0.5f * (1f - p.T));
				puffs[i] = p;
			}
		}

		static bool Ready() {
			if (Main.dedServ)
				return false;
			shape ??= ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/CloudShape", AssetRequestMode.ImmediateLoad);
			composite ??= ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/CloudComposite", AssetRequestMode.ImmediateLoad);
			noise ??= ModContent.Request<Texture2D>("ArcaneSyntax/Assets/FX/cloud_noise", AssetRequestMode.ImmediateLoad);
			atlas ??= ModContent.Request<Texture2D>("ArcaneSyntax/Assets/FX/InkPixelAtlas", AssetRequestMode.ImmediateLoad);
			if (disc == null) {
				// a hard-edged disc quad: the shape shader makes its own soft falloff from the uv
				var data = new Color[64 * 64];
				for (int y = 0; y < 64; y++)
					for (int x = 0; x < 64; x++) {
						float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32f)) / 32f;
						data[y * 64 + x] = Color.White * MathHelper.Clamp((1f - d) * 32f, 0f, 1f);
					}
				disc = new Texture2D(Main.graphics.GraphicsDevice, 64, 64);
				disc.SetData(data);
			}
			return shape.IsLoaded && composite.IsLoaded && noise.IsLoaded && atlas.IsLoaded;
		}

		static (uint, InkStyle) Key(in FlamePuff p) => (p.Ink.PackedValue, p.Style);

		/// <summary>The material's ink pattern as its own wrapping texture: row = material, first 128 px tile of the atlas.</summary>
		static Texture2D Pattern(InkStyle style) {
			int i = (int)style;
			if (patterns[i] != null)
				return patterns[i];
			var tex = atlas.Value;
			const int tile = 128;
			var data = new Color[tile * tile];
			tex.GetData(0, new Rectangle(0, i * tile, tile, tile), data, 0, data.Length);
			var t = new Texture2D(Main.graphics.GraphicsDevice, tile, tile);
			t.SetData(data);
			return patterns[i] = t;
		}

		static void Render(On_Main.orig_CheckMonoliths orig) {
			orig();
			drawnColours.Clear();
			if (Main.gameMenu || puffs.Count == 0 || !Ready())
				return;
			var gd = Main.graphics.GraphicsDevice;
			var view = new Rectangle((int)Main.screenPosition.X - 32, (int)Main.screenPosition.Y - 32, Main.screenWidth + 64, Main.screenHeight + 64);
			origin = new Vector2(view.X, view.Y);
			int w = view.Width / 2, h = view.Height / 2;
			foreach (var p in puffs) {
				var k = Key(p);
				if (!drawnColours.Contains(k) && drawnColours.Count < MaxColours)
					drawnColours.Add(k);
			}
			var prev = gd.GetRenderTargets();
			var fx = shape.Value;
			fx.Parameters["noiseTex"]?.SetValue(noise.Value);
			var m = Matrix.CreateTranslation(-origin.X, -origin.Y, 0f) * Matrix.CreateScale(0.5f);
			var sb = Main.spriteBatch;
			foreach (var key in drawnColours) {
				if (!targets.TryGetValue(key, out var target) || target == null || target.IsDisposed || target.Width != w || target.Height != h) {
					target?.Dispose();
					target = new RenderTarget2D(gd, w, h, false, SurfaceFormat.HalfVector4, DepthFormat.None);
					targets[key] = target;
				}
				gd.SetRenderTarget(target);
				gd.Clear(Color.Transparent);
				sb.Begin(SpriteSortMode.Deferred, Add, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, fx, m);
				// R = density-weighted age, A = density: overlaps add up unclipped, independent of drawing order
				foreach (var p in puffs) {
					if (Key(p) != key)
						continue;
					sb.Draw(disc, p.Pos, null, new Color(p.T, p.Seed, 0f, 1f), 0f, new Vector2(32f), p.CurrentSize * 2f / 64f, SpriteEffects.None, 0f);
				}
				sb.End();
			}
			gd.SetRenderTargets(prev);
		}

		static void DrawLayer(On_Main.orig_DrawProjectiles orig, Main self) {
			if (drawnColours.Count > 0 && Ready())
				foreach (var key in drawnColours)
					if (targets.TryGetValue(key, out var target) && target != null && !target.IsDisposed)
						Draw(key, target);
			orig(self);
		}

		static void Draw((uint, InkStyle) key, RenderTarget2D target) {
			var ink = new Color { PackedValue = key.Item1 };
			// the spell colour as hot matter: a white-hot young part cooling into a deep tone of the colour
			var young = Color.Lerp(ink, Color.White, 0.75f);
			var old = Color.Lerp(ink, Color.Black, 0.45f);
			var rim = Color.Lerp(ink, Color.White, 0.55f);
			var fx = composite.Value;
			fx.Parameters["texel"]?.SetValue(new Vector2(1f / target.Width, 1f / target.Height));
			fx.Parameters["young"]?.SetValue(young.ToVector4());
			fx.Parameters["old"]?.SetValue(old.ToVector4() * new Vector4(1f, 1f, 1f, 0.7f));
			fx.Parameters["rim"]?.SetValue(rim.ToVector4());
			fx.Parameters["tint"]?.SetValue(Vector3.One);
			fx.Parameters["recolor"]?.SetValue(1f);
			fx.Parameters["noiseTex"]?.SetValue(noise.Value);
			var sky = Pattern(key.Item2);
			fx.Parameters["skyTex"]?.SetValue(sky);
			fx.Parameters["skyRepeat"]?.SetValue(new Vector2(target.Width / (float)sky.Width, target.Height / (float)sky.Height));
			// the pattern is fixed to the world (half size buffer: half the offset) and creeps up slowly, like rising heat
			var off = origin * 0.5f + new Vector2(0f, -Main.GlobalTimeWrappedHourly * 10f);
			fx.Parameters["skyOffset"]?.SetValue(new Vector2(off.X / sky.Width, off.Y / sky.Height));
			var sb = Main.spriteBatch;
			// a haze under every puff so the body sits in its own glow
			sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
			var glow = SoftGlow.Texture;
			foreach (var p in puffs) {
				if (Key(p) != key)
					continue;
				float a = 0.3f * System.Math.Min(1f, p.T / 0.15f) * (1f - p.T);
				sb.Draw(glow, p.Pos - Main.screenPosition, null, Color.Lerp(young, ink, p.T) * a, 0f, glow.Size() / 2f, p.CurrentSize * 3.2f / glow.Width, SpriteEffects.None, 0f);
			}
			sb.End();
			sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, fx, Main.GameViewMatrix.TransformationMatrix);
			sb.Draw(target, origin - Main.screenPosition, null, Color.White, 0f, Vector2.Zero, 2f, SpriteEffects.None, 0f);
			sb.End();
		}
	}
}
