using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Heal hearts: several sprites of different sizes appear at the healed target, float up swaying and fade.
	/// Drawn right after dust, unsmoothed. Client only.
	/// </summary>
	public class HealHearts : ModSystem
	{
		struct Heart
		{
			public Vector2 Pos, Vel;
			public float Scale, Phase;
			public int Age, Life;
		}

		static readonly List<Heart> hearts = new();
		static Asset<Texture2D> art;

		public override void Load() {
			if (!Main.dedServ)
				On_Main.DrawDust += DrawAfterDust;
		}

		public override void Unload() {
			art = null;
			hearts.Clear();
		}

		public override void OnWorldUnload() => hearts.Clear();

		/// <summary><paramref name="count"/> hearts at random spots of <paramref name="who"/>'s body.</summary>
		public static void Spawn(Entity who, int count = 4) {
			Net.FxMirror.Hearts(who, count);
			if (Main.dedServ || who == null)
				return;
			for (int i = 0; i < count; i++)
				hearts.Add(new Heart {
					Pos = who.position + new Vector2(Main.rand.NextFloat(who.width), Main.rand.NextFloat(who.height * 0.7f)),
					Vel = new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), -Main.rand.NextFloat(0.6f, 1.3f)),
					Scale = Main.rand.NextFloat(0.8f, 1.15f),
					Phase = Main.rand.NextFloat(MathHelper.TwoPi),
					Life = Main.rand.Next(40, 70),
				});
		}

		public override void PostUpdateDusts() {
			for (int i = hearts.Count - 1; i >= 0; i--) {
				var h = hearts[i];
				if (++h.Age >= h.Life) {
					hearts.RemoveAt(i);
					continue;
				}
				h.Pos += h.Vel + new Vector2(System.MathF.Sin(h.Age * 0.15f + h.Phase) * 0.35f, 0f);
				h.Vel *= 0.985f;
				hearts[i] = h;
			}
		}

		static void DrawAfterDust(On_Main.orig_DrawDust orig, Main self) {
			orig(self);
			if (hearts.Count == 0)
				return;
			art ??= ModContent.Request<Texture2D>("ArcaneSyntax/Assets/FX/HealHeart", AssetRequestMode.ImmediateLoad);
			var tex = art.Value;
			var sb = Main.spriteBatch;
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			foreach (var h in hearts) {
				float u = h.Age / (float)h.Life;
				// fades in over 6 ticks, out over the last third
				float a = System.Math.Min(1f, h.Age / 6f) * System.Math.Min(1f, (1f - u) * 3f);
				var at = new Vector2((int)(h.Pos.X - Main.screenPosition.X), (int)(h.Pos.Y - Main.screenPosition.Y));
				sb.Draw(tex, at, null, Color.White * a, 0f, tex.Size() / 2f, h.Scale, SpriteEffects.None, 0f);
			}
			sb.End();
		}
	}
}
