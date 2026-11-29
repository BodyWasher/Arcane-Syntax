using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Gravity lenses (<c>Lens.fx</c>): the screen is pulled toward a point, strongest just outside the radius, fading to nothing
	/// at 2.4 radii. A lens lives while it is fed: the effect calls <see cref="Add"/> every tick from AI. At most
	/// <see cref="Max"/>; the weakest extras are dropped.
	/// </summary>
	public class Lenses : ModSystem
	{
		const string Key = "ArcaneSyntax:Lens";
		const int Max = 4;
		static readonly Vector4[] next = new Vector4[Max];
		static readonly Vector4[] data = new Vector4[Max];
		static int count;

		public override void Load() {
			if (Main.dedServ)
				return;
			Filters.Scene[Key] = new Filter(new ScreenShaderData(ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/Lens"), "Lens").UseOpacity(0f), EffectPriority.High);
		}

		public override void OnWorldUnload() => Deactivate();

		public override void Unload() => Deactivate();

		static void Deactivate() {
			count = 0;
			if (Main.dedServ)
				return;
			var f = Filters.Scene[Key];
			if (f != null && f.IsActive()) {
				f.GetShader().UseOpacity(0f);
				f.Opacity = 0f;
				Filters.Scene.Deactivate(Key);
			}
		}

		/// <summary>A lens for this tick: center (world), radius (px), strength 0..1.5.</summary>
		public static void Add(Vector2 world, float radius, float strength) {
			if (Main.dedServ || strength <= 0f || radius < 1f)
				return;
			var lens = new Vector4(world.X - Main.offScreenRange, world.Y - Main.offScreenRange, radius, strength);
			if (count < Max) {
				next[count++] = lens;
				return;
			}
			int weakest = 0;
			for (int i = 1; i < Max; i++)
				if (next[i].W < next[weakest].W)
					weakest = i;
			if (next[weakest].W < strength)
				next[weakest] = lens;
		}

		public override void PostUpdateEverything() {
			if (Main.dedServ)
				return;
			var f = Filters.Scene[Key];
			if (f == null)
				return;
			for (int i = 0; i < Max; i++)
				data[i] = i < count ? next[i] : Vector4.Zero;
			if (count > 0) {
				if (!f.IsActive())
					Filters.Scene.Activate(Key, new Vector2(next[0].X, next[0].Y));
				var shader = f.GetShader();
				shader.UseOpacity(1f);
				f.Opacity = 1f;
				shader.Shader?.Parameters["lenses"]?.SetValue(data);
			}
			else if (f.IsActive()) {
				f.GetShader().UseOpacity(0f);
				f.Opacity = 0f;
				Filters.Scene.Deactivate(Key);
			}
			count = 0;
		}
	}
}
