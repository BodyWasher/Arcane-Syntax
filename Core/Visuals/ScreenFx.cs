using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Camera: a kick along a hit with a springy return (<see cref="Kick"/>), shake (<see cref="Shake"/>) and a short zoom to a
	/// point (<see cref="ZoomAt"/>).
	/// </summary>
	public class ScreenFx : ModSystem
	{
		static float shake, shakeDecay = 0.9f;
		static float zoom, zoomTarget;
		static int zoomHold;
		static Vector2 kickOffset, kickVel, zoomFocus;
		static bool zoomFocused;

		/// <summary>Camera kick along <paramref name="dir"/>, returning on a spring with overshoot; repeated kicks add up.</summary>
		public static void Kick(Vector2 dir, float strength) {
			if (Main.dedServ || dir == Vector2.Zero)
				return;
			dir.Normalize();
			kickVel += dir * strength * 0.9f;
		}

		/// <summary>Fast shake; <paramref name="decay"/> is the share that remains each tick.</summary>
		public static void Shake(float strength, float decay = 0.9f) {
			if (Main.dedServ || strength < shake)
				return;
			shake = strength;
			shakeDecay = decay;
		}

		/// <summary>Zoom by <paramref name="amount"/> (0.1 is 10%) toward a world point, held for <paramref name="holdTicks"/>, then released.</summary>
		public static void ZoomAt(Vector2 world, float amount, int holdTicks) {
			if (Main.dedServ)
				return;
			zoomFocus = world;
			zoomFocused = true;
			zoomTarget = System.Math.Max(zoomTarget, amount);
			zoomHold = System.Math.Max(zoomHold, holdTicks);
		}

		public override void PostUpdateEverything() {
			if (zoomHold > 0)
				zoomHold--;
			else
				zoomTarget *= 0.9f;
			zoom += (zoomTarget - zoom) * 0.12f;
			if (zoom < 0.001f && zoomTarget < 0.001f) {
				zoom = zoomTarget = 0;
				zoomFocused = false;
			}
			kickVel += -kickOffset * 0.32f;
			kickVel *= 0.72f;
			kickOffset += kickVel;
			if (kickOffset.Length() < 0.05f && kickVel.Length() < 0.05f)
				kickOffset = kickVel = Vector2.Zero;
		}

		public override void ModifyScreenPosition() {
			Main.screenPosition += kickOffset;
			if (zoomFocused && zoom > 0.001f)
				Main.screenPosition += (zoomFocus - (Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) / 2f)) * (zoom / (1f + zoom)) * 0.6f;
			if (shake <= 0.05f) {
				shake = 0;
				return;
			}
			Main.screenPosition += Main.rand.NextVector2Circular(shake, shake);
			shake *= shakeDecay;
		}

		public override void ModifyTransformMatrix(ref SpriteViewMatrix transform) {
			if (zoom > 0f)
				transform.Zoom *= 1f + zoom;
		}

		public override void OnWorldUnload() {
			shake = zoom = zoomTarget = 0;
			zoomHold = 0;
			kickOffset = kickVel = zoomFocus = Vector2.Zero;
			zoomFocused = false;
		}
	}

	/// <summary>
	/// Up to 8 screen refraction rings at once (<c>Assets/FX/Shaders/HitFrame.fx</c>), each expanding or contracting. Holds the
	/// screen filter, on while any ring lives. Does not work with retro lighting (game filters are off there): no rings.
	/// </summary>
	public class Shockwaves : ModSystem
	{
		const string Key = "ArcaneSyntax:HitFrame";
		const int Max = 8;

		struct Ring
		{
			public Vector2 At;
			public float From, To, Width, Strength;
			public int Life, Age;
		}

		static readonly Ring[] rings = new Ring[Max];
		static int count;
		static readonly Vector4[] posData = new Vector4[Max];
		static readonly float[] powData = new float[Max];

		public override void Load() {
			if (Main.dedServ)
				return;
			Filters.Scene[Key] = new Filter(new ScreenShaderData(ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/HitFrame"), "Hit").UseOpacity(0f), EffectPriority.VeryHigh);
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

		/// <summary>
		/// Ring: radius from <paramref name="fromRadius"/> to <paramref name="toRadius"/> (world px) over <paramref name="life"/> ticks.
		/// Expanding fades out; contracting (to &lt; from) fades in and out.
		/// </summary>
		public static void Add(Vector2 world, float fromRadius, float toRadius, float width, float strength, int life) {
			if (Main.dedServ)
				return;
			var ring = new Ring { At = world, From = fromRadius, To = toRadius, Width = width, Strength = strength, Life = System.Math.Max(1, life) };
			if (count < Max) {
				rings[count++] = ring;
				return;
			}
			int weakest = 0;
			float low = float.MaxValue;
			for (int i = 0; i < count; i++) {
				float s = Power(rings[i]);
				if (s < low) {
					low = s;
					weakest = i;
				}
			}
			rings[weakest] = ring;
		}

		static float Power(in Ring r) {
			float u = System.Math.Min(1f, (float)r.Age / r.Life);
			float fade = r.To < r.From ? (float)System.Math.Sin(System.Math.PI * u) : (1f - u) * (1f - u);
			return r.Strength * fade;
		}

		public override void PostUpdateEverything() {
			if (Main.dedServ)
				return;
			var f = Filters.Scene[Key];
			if (f == null)
				return;
			for (int i = count - 1; i >= 0; i--) {
				if (rings[i].Age >= rings[i].Life)
					rings[i] = rings[--count];
				else
					rings[i].Age++;
			}
			if (count > 0) {
				if (!f.IsActive())
					Filters.Scene.Activate(Key, rings[0].At);
				for (int i = 0; i < Max; i++) {
					if (i < count) {
						var r = rings[i];
						float u = System.Math.Min(1f, (float)r.Age / r.Life);
						float e = 1f - (1f - u) * (1f - u) * (1f - u);
						// the filter's uScreenPosition is lower by offScreenRange (vanilla subtracts it from uTargetPosition too), so subtract it from our points as well
						posData[i] = new Vector4(r.At.X - Main.offScreenRange, r.At.Y - Main.offScreenRange, MathHelper.Lerp(r.From, r.To, e), System.Math.Max(r.Width, 1f));
						powData[i] = Power(r);
					}
					else {
						posData[i] = new Vector4(0f, 0f, 0f, 1f);
						powData[i] = 0f;
					}
				}
				var data = f.GetShader();
				data.UseOpacity(1f);
				f.Opacity = 1f;
				var fx = data.Shader;
				if (fx != null) {
					fx.Parameters["rings"]?.SetValue(posData);
					fx.Parameters["ringPower"]?.SetValue(powData);
				}
			}
			else if (f.IsActive()) {
				f.GetShader().UseOpacity(0f);
				f.Opacity = 0f;
				Filters.Scene.Deactivate(Key);
			}
		}
	}

	/// <summary>
	/// Hit frame: a camera kick along the hit, shake, a short zoom to the point and a refraction ring.
	/// <paramref name="power"/> is 0..1.5.
	/// </summary>
	public static class HitFx
	{
		public static void Frame(Vector2 where, float power, Vector2 dir = default) {
			if (Main.dedServ)
				return;
			power = MathHelper.Clamp(power, 0f, 1.5f);
			var along = dir == Vector2.Zero ? Vector2.UnitY : Vector2.Normalize(dir);
			ScreenFx.Kick(along, 6f + 16f * power);
			ScreenFx.Shake(2f + 5f * power, 0.8f);
			ScreenFx.ZoomAt(where, 0.02f + 0.04f * power, 3 + (int)(5 * power));
			Shockwaves.Add(where, 0f, 170f + 170f * power, 24f + 22f * power, power, 26);
		}
	}
}
