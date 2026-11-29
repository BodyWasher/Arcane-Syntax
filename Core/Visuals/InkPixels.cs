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
	/// Ink pixels: a swarm of single art pixels (2x2 world px, on the art grid), sometimes 2x2 and
	/// 2x1 pieces. A pixel has no color of its own: it is a window into the pattern of its kind in the spell's material
	/// (atlas <c>InkPixelAtlas.png</c>: row = <see cref="InkStyle"/>, column = kind; shader <c>InkPixel_&lt;Material&gt;.fx</c>).
	/// Kinds: <see cref="Kind.Flow"/> (light, melt), <see cref="Kind.Crust"/> (heavy, slag), <see cref="Kind.Spark"/>; each
	/// pixel picks one at random. They cool from the spell-colour core to dark, fall, slow in the air and bounce off blocks.
	/// Presets: <see cref="Burst"/>, <see cref="Shed"/> (along a moving edge), <see cref="Gather"/>. Drawn in the front slot of
	/// the pixel layer. Local to this client; the cap follows the visuals preset (<see cref="VisualsConfig"/>).
	/// </summary>
	public class InkPixels : ModSystem
	{
		public enum Kind : byte { Flow, Crust, Spark, Any }

		struct P
		{
			public Vector2 Pos, Vel, Home, From;
			public float Life, Age, Grav, Drag, Seed;
			public Kind Kind;
			public byte Style, W, H;
			public bool Homing;
			public Color Ink;
			public Entity Follow;   // pulled to a moving target (healing: to the player)
		}

		const int Tile = 128, Styles = 10;
		// no cap: the array doubles when full
		static P[] all = new P[4096];
		static int count;
		static readonly Asset<Effect>[] shaders = new Asset<Effect>[Styles];
		static Asset<Texture2D> atlas;
		static readonly List<(byte style, Color ink)> groups = new();

		/// <summary>Fall weight per material: wind and light almost float, earth and blood are heavier.</summary>
		static readonly float[] Weight = { 1f, 1f, 1.1f, 1.2f, 0.7f, 1.2f, 0.5f, 0.4f, 0.25f, 1.3f };

		public override void Load() {
			if (Main.dedServ)
				return;
			PixelLayer.AddSource(PixelLayer.Slot.Front, () => count > 0, Draw);
		}

		public override void Unload() {
			ClearAll();
			Array.Clear(shaders);
			atlas = null;
		}

		public override void OnWorldUnload() => ClearAll();

		static void ClearAll() {
			if (count > 0)
				Array.Clear(all, 0, count);
			count = 0;
			groups.Clear();
		}

		/// <summary>
		/// Room for a new pixel by preset (<see cref="VisualsConfig"/>): the default has no cap and the array grows; "Weak" replaces
		/// a random pixel at the cap; "Weakest" has no pixels (false).
		/// </summary>
		static bool Room() {
			int cap = VisualsConfig.PixelCap;
			if (cap < 0)
				return false;
			if (cap > 0 && count >= cap) {
				int i = Main.rand.Next(count);
				all[i] = all[--count];
			}
			if (count >= all.Length)
				System.Array.Resize(ref all, all.Length * 2);
			return true;
		}

		static Kind Pick(Kind k) => k != Kind.Any ? k : Main.rand.Next(10) switch { < 4 => Kind.Flow, < 7 => Kind.Spark, _ => Kind.Crust };

		static byte StyleIndex(InkStyle style) => (byte)Math.Clamp((int)style, 0, Styles - 1);

		/// <summary>
		/// One pixel. <paramref name="life"/> is in ticks; sparks are lighter, crust heavier. <paramref name="gravity"/> overrides
		/// the material's weight (0 hangs in place, for Stasis and Snare).
		/// </summary>
		public static void Spawn(Vector2 at, Vector2 vel, int life, InkStyle style, Color ink, Kind kind = Kind.Any, bool big = false, float gravity = -1f) {
			Net.FxMirror.Pixel(at, vel, life, style, ink, kind, big, gravity);
			if (Main.dedServ)
				return;
			if (!Room())
				return;
			kind = Pick(kind);
			byte s = StyleIndex(style);
			// mixed sizes: mostly single pixels, some 2x2 and 2x1 (lying or standing)
			byte w = 1, h = 1;
			int shape = big ? 1 : Main.rand.Next(20);
			if (shape < 3)
				w = h = 2;
			else if (shape < 6) {
				if (Main.rand.NextBool())
					w = 2;
				else
					h = 2;
			}
			all[count++] = new P {
				Pos = at, Vel = vel, Life = Math.Max(8, life) * Main.rand.NextFloat(0.7f, 1.3f), Kind = kind, Style = s, W = w, H = h, Ink = ink,
				Grav = gravity >= 0f ? gravity : kind switch { Kind.Spark => 0.06f, Kind.Crust => 0.22f, _ => 0.16f } * Weight[s] * Main.rand.NextFloat(0.7f, 1.3f),
				Drag = gravity == 0f ? 0.9f : kind == Kind.Spark ? 0.95f : 0.975f, Seed = Main.rand.NextFloat(),
			};
		}

		/// <summary>Burst from a point: <paramref name="n"/> pixels around <paramref name="dir"/> (zero = all directions) within
		/// <paramref name="spread"/> radians, up to <paramref name="speed"/>; <paramref name="big"/> makes only fat 2x2 ones.</summary>
		public static void Burst(Vector2 at, int n, float speed, InkStyle style, Color ink, Vector2 dir = default, float spread = MathHelper.TwoPi,
			int life = 40, Kind kind = Kind.Any, bool big = false) {
			Net.FxMirror.Burst(at, n, speed, style, ink, dir, spread, life, kind, big);
			using var mute = Net.FxMirror.Mute();
			float baseAngle = dir == Vector2.Zero ? 0f : dir.ToRotation();
			for (int k = 0; k < n; k++) {
				float a = dir == Vector2.Zero ? Main.rand.NextFloat(MathHelper.TwoPi) : baseAngle + Main.rand.NextFloat(-0.5f, 0.5f) * spread;
				// most are slow and a few fly far: a dense core and a ragged edge
				float v = speed * (0.1f + 0.9f * MathF.Pow(Main.rand.NextFloat(), 2.6f));
				Spawn(at + Main.rand.NextVector2Circular(4f, 4f), a.ToRotationVector2() * v, life, style, ink, kind, big);
			}
		}

		/// <summary>Shedding from a moving edge (blade swing, projectile flight): <paramref name="n"/> pixels on the segment
		/// <paramref name="a"/>-<paramref name="b"/>, carried by the edge's motion and flying off it.</summary>
		public static void Shed(Vector2 a, Vector2 b, Vector2 edgeVel, int n, InkStyle style, Color ink, int life = 30) {
			Net.FxMirror.Shed(a, b, edgeVel, n, style, ink, life);
			using var mute = Net.FxMirror.Mute();
			for (int k = 0; k < n; k++) {
				float u = MathF.Sqrt(Main.rand.NextFloat());   // biased toward b, where the edge moves faster
				var at = Vector2.Lerp(a, b, u);
				var vel = edgeVel * u * Main.rand.NextFloat(0.15f, 0.55f) + Main.rand.NextVector2Circular(2.2f, 2.2f);
				Spawn(at, vel, life, style, ink);
			}
		}

		/// <summary>Gathering into a point: <paramref name="n"/> pixels start on a ring around <paramref name="target"/> and arrive
		/// together at the end of their life, heating up on the way.</summary>
		public static void Gather(Vector2 target, float radius, int n, int life, InkStyle style, Color ink, Kind kind = Kind.Any) {
			Net.FxMirror.Gather(target, radius, n, life, style, ink, kind);
			if (Main.dedServ)
				return;
			float baseLife = Math.Max(8, life);
			for (int k = 0; k < n; k++) {
				if (!Room())
					return;
				var from = target + Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2() * radius * Main.rand.NextFloat(0.7f, 1.15f);
				all[count++] = new P {
					Pos = from, From = from, Home = target, Homing = true, Kind = Pick(kind), Style = StyleIndex(style), Ink = ink,
					Seed = Main.rand.NextFloat(), Life = baseLife * Main.rand.NextFloat(0.85f, 1f),
				};
			}
		}

		/// <summary>
		/// Flight to a moving target (Vampirism, Siphon: to whoever is healed): <paramref name="n"/> pixels scatter in a puff at
		/// <paramref name="from"/>, then fly to <paramref name="to"/> over <paramref name="life"/> ticks, ease-in; they follow the target.
		/// </summary>
		public static void GatherTo(Entity to, Vector2 from, float spread, int n, int life, InkStyle style, Color ink, Kind kind = Kind.Any) {
			Net.FxMirror.GatherTo(to, from, spread, n, life, style, ink, kind);
			if (Main.dedServ || to == null)
				return;
			for (int k = 0; k < n; k++) {
				if (!Room())
					return;
				var start = from + Main.rand.NextVector2Circular(spread, spread);
				all[count++] = new P {
					Pos = start, From = start, Home = to.Center, Homing = true, Follow = to, Kind = Pick(kind), Style = StyleIndex(style), Ink = ink,
					Seed = Main.rand.NextFloat(), Life = Math.Max(8, life) * Main.rand.NextFloat(0.8f, 1.1f),
				};
			}
		}

		public override void PostUpdateEverything() {
			if (Main.dedServ || count == 0)
				return;
			for (int i = count - 1; i >= 0; i--) {
				ref P p = ref all[i];
				p.Age++;
				if (p.Age >= p.Life) {
					all[i] = all[--count];
					continue;
				}
				if (p.Homing) {
					// ease-in curve with a slight swirl, no physics; the arrival point follows the moving target
					if (p.Follow is { active: true })
						p.Home = p.Follow.Center;
					float hu = p.Age / p.Life;
					var path = p.Home - p.From;
					var perp = path.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
					var hp = Vector2.Lerp(p.From, p.Home, hu * hu * hu) + perp * MathF.Sin(hu * MathHelper.Pi) * 10f * (p.Seed - 0.5f);
					p.Vel = hp - p.Pos;
					p.Pos = hp;
					continue;
				}
				p.Vel.Y += p.Grav;
				p.Vel *= p.Drag;
				var next = p.Pos + p.Vel;
				if (Collision.SolidCollision(next - Vector2.One, 2, 2)) {
					// block hit: a low bounce and loss of heat (sparks hop, crust settles)
					bool floor = Collision.SolidCollision(new Vector2(p.Pos.X, next.Y) - Vector2.One, 2, 2);
					if (floor)
						p.Vel.Y *= p.Kind == Kind.Crust ? -0.1f : -0.35f;
					else
						p.Vel.X *= -0.4f;
					p.Vel.X *= 0.7f;
					p.Age += p.Life * 0.08f;
					continue;
				}
				p.Pos = next;
				// some glow while hot
				if ((i & 15) == 0 && p.Kind != Kind.Crust)
					Lighting.AddLight(p.Pos, p.Ink.ToVector3() * 0.6f * (1f - p.Age / p.Life));
			}
		}

		/// <summary>Palette from the spell colour: deep, mid, core.</summary>
		static void SetPalette(Effect e, Color ink) {
			var c = ink.ToVector3();
			e.Parameters["uDeep"]?.SetValue(c * 0.32f + new Vector3(0.03f, 0.02f, 0.05f));
			e.Parameters["uMid"]?.SetValue(c);
			e.Parameters["uCore"]?.SetValue(Vector3.Lerp(c, Vector3.One, 0.6f));
		}

		/// <summary>Pixel layer: one pass per material + colour pair (few on screen), pixel by pixel.</summary>
		static void Draw() {
			atlas ??= ModContent.Request<Texture2D>("ArcaneSyntax/Assets/FX/InkPixelAtlas", AssetRequestMode.ImmediateLoad);
			var tex = atlas.Value;
			float t = Main.GlobalTimeWrappedHourly;
			var sb = Main.spriteBatch;
			var view = new Rectangle((int)Main.screenPosition.X - 8, (int)Main.screenPosition.Y - 8, Main.screenWidth + 16, Main.screenHeight + 16);

			groups.Clear();
			for (int i = 0; i < count; i++) {
				var key = (all[i].Style, all[i].Ink);
				if (!groups.Contains(key))
					groups.Add(key);
			}
			foreach (var (style, ink) in groups) {
				var e = (shaders[style] ??= ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/InkPixel_" + (InkStyle)style, AssetRequestMode.ImmediateLoad)).Value;
				e.Parameters["time"]?.SetValue(t);
				SetPalette(e, ink);
				sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointWrap, DepthStencilState.None, RasterizerState.CullNone, e,
					Main.GameViewMatrix.TransformationMatrix);
				for (int i = 0; i < count; i++) {
					ref P p = ref all[i];
					if (p.Style != style || p.Ink != ink)
						continue;
					// on the art grid: even world coordinates, size in art pixels
					int pw = Math.Max(1, (int)p.W), ph = Math.Max(1, (int)p.H);
					int x = (int)MathF.Floor(p.Pos.X / 2f) * 2, y = (int)MathF.Floor(p.Pos.Y / 2f) * 2;
					if (!view.Contains(x, y))
						continue;
					float u = p.Age / p.Life;
					float heat = p.Homing ? 0.35f + 0.65f * u : 1f - u;
					// fades in over a couple of ticks, out over the last third (gather: in over the first quarter, out over the last 8%)
					float a = p.Homing ? Math.Min(1f, u * 4f) * Math.Min(1f, (1f - u) / 0.08f)
						: Math.Min(1f, p.Age / 2f) * Math.Min(1f, (1f - u) * 3f);
					// the pattern flows: light flows, crust barely moves, sparks flicker fast
					float flow = p.Kind switch { Kind.Flow => 6f, Kind.Crust => 1.2f, _ => 23f };
					int tx = Math.Min(Tile - pw, ((int)(x / 2 + t * flow) % Tile + Tile) % Tile) + (int)p.Kind * Tile;
					int ty = Math.Min(Tile - ph, ((int)(y / 2 - t * flow * 0.6f) % Tile + Tile) % Tile) + style * Tile;
					var col = new Color(heat, p.Kind switch { Kind.Flow => 0f, Kind.Crust => 0.5f, _ => 1f }, p.Seed, a);
					sb.Draw(tex, new Rectangle(x - (int)Main.screenPosition.X, y - (int)Main.screenPosition.Y, pw * 2, ph * 2), new Rectangle(tx, ty, pw, ph), col);
				}
				sb.End();
			}
		}
	}
}
