using System;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Forms.Spores
{
	/// <summary>
	/// Spore: a slow thick spell bolt that slows down and lives ~1.7 s. Drawn as a pixel circle (2 px cells) with a dark outline in the spell colour.
	/// </summary>
	public class SporeBolt : SpellBolt
	{
		/// <summary>Radius in cells; a cell is 2 screen pixels (like an art pixel at 2x).</summary>
		const int RadiusCells = 5;
		const int Cell = 2;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.timeLeft = 100;
		}

		protected override int BaseSize => 18;

		// the spore bursts rather than crashes: pixels fly in all directions
		protected override Vector2 BurstDirection => Vector2.Zero;

		protected override void Steer() => Projectile.velocity *= 0.985f;

		/// <summary>Extend: the spore lasts a second longer per Extend.</summary>
		protected override void OnExtend(int count) => Projectile.timeLeft += 60 * count;

		protected override void Trail(Color ink) {
			if (Main.rand.NextBool(3)) {
				Core.Visuals.InkSparks.Spawn(Projectile.Center, Main.rand.NextVector2Circular(0.4f, 0.4f), ink * 0.61f, 0.9f, Core.Visuals.InkSparks.Motion.Float);
			}
		}

		/// <summary>Bursts: a ring of pollen in the spore colour.</summary>
		public override void OnKill(int timeLeft) {
			var ink = Ink;
			int count = (int)(12 * Width);
			for (int i = 0; i < count; i++) {
				var v = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / count) * 2.2f * Width;
				Core.Visuals.InkSparks.Spawn(Projectile.Center, v * Main.rand.NextFloat(0.6f, 1.4f), ink, 1.1f, Core.Visuals.InkSparks.Motion.Float);
			}
			Core.Visuals.InkPixels.Burst(Projectile.Center, (int)(30 * Width), 5f * Width, Style, ink, life: 34);
			SoundEngine.PlaySound(SoundID.Item54 with { Volume = 0.35f, MaxInstances = 4 }, Projectile.Center);
		}

		public override bool PreDraw(ref Color lightColor) {
			var ink = Ink;
			var outline = Color.Lerp(ink, Color.Black, 0.6f);
			var core = Color.Lerp(ink, Color.White, 0.55f);
			// center snapped to the screen grid so cells do not swim on subpixels
			var center = Projectile.Center - Main.screenPosition;
			int cx = (int)center.X / Cell * Cell, cy = (int)center.Y / Cell * Cell;
			int r = (int)(RadiusCells * Width);
			for (int y = -r; y <= r; y++)
				for (int x = -r; x <= r; x++) {
					float d = MathF.Sqrt(x * x + y * y);
					if (d > r + 0.3f)
						continue;
					var c = d > r - 0.9f ? outline : d < r * 0.45f ? core : ink;
					Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, new Vector2(cx + x * Cell, cy + y * Cell), new Rectangle(0, 0, 1, 1),
						c, 0f, Vector2.Zero, new Vector2(Cell, Cell), Microsoft.Xna.Framework.Graphics.SpriteEffects.None);
				}
			return false;
		}
	}
}
