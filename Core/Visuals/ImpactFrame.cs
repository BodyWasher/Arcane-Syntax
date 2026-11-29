using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Hit-stop frame: for a tick or two the picture goes two-tone (dark turns white, lit turns almost black, <c>ImpactFrame.fx</c>).
	/// Does not work with retro lighting (no filters there).
	/// </summary>
	public class ImpactFrame : ModSystem
	{
		const string Key = "ArcaneSyntax:ImpactFrame";
		static int left;

		public override void Load() {
			if (Main.dedServ)
				return;
			Filters.Scene[Key] = new Filter(new ScreenShaderData(ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/ImpactFrame"), "Impact")
				.UseIntensity(0f).UseOpacity(0f), EffectPriority.VeryHigh);
		}

		/// <summary>Two-tone picture for <paramref name="ticks"/> ticks, starting now.</summary>
		public static void Flash(int ticks = 2) {
			if (!Main.dedServ)
				left = System.Math.Max(left, ticks);
		}

		public override void PostUpdateEverything() {
			if (Main.dedServ)
				return;
			var f = Filters.Scene[Key];
			if (f == null)
				return;
			if (left > 0) {
				left--;
				if (!f.IsActive())
					Filters.Scene.Activate(Key, Main.LocalPlayer.Center);
				f.GetShader().UseIntensity(1f).UseOpacity(1f).UseProgress(0f);
				f.Opacity = 1f;
			}
			else if (f.IsActive()) {
				f.GetShader().UseIntensity(0f).UseOpacity(0f).UseProgress(0f);
				f.Opacity = 0f;
				Filters.Scene.Deactivate(Key);
			}
		}

		public override void OnWorldUnload() => Deactivate();

		public override void Unload() => Deactivate();

		static void Deactivate() {
			left = 0;
			if (Main.dedServ)
				return;
			var f = Filters.Scene[Key];
			if (f != null && f.IsActive()) {
				f.GetShader().UseIntensity(0f).UseOpacity(0f).UseProgress(0f);
				f.Opacity = 0f;
				Filters.Scene.Deactivate(Key);
			}
		}
	}
}
