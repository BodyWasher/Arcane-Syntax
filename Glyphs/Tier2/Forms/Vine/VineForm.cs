using System.Collections.Generic;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Forms.Vine
{
	/// <summary>
	/// Vine: a thorn grows from the caster toward the cursor one segment at a time (like Vilethorn), through blocks, up to
	/// 16 segments; it hits every creature on its line once, then crumbles. The tip fires the chain on what it ends in.
	/// </summary>
	public class VineForm : FormGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 2;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 28;
		public override int PlaceholderIcon => ItemID.Vilethorn;
		public override Color InkColor => new(130, 190, 80);
		public override AugmentStat AcceptedAugments => AugmentStat.Split | AugmentStat.Radius | AugmentStat.Speed | AugmentStat.Shatter;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Vilethorn);

		public const float SegmentLength = 16f;   // one 8 px art segment at x2

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			SpellBolt.Fire<VineTip>(cast, player.Center + dir * 12f, dir * SegmentLength);
			SoundEngine.PlaySound(SoundID.Item17 with { Pitch = -0.2f }, player.Center);
		}
	}

	/// <summary>
	/// The growing tip: one segment per tick (two with Accelerate). As soon as the last segment is out, the vine dissolves from
	/// its base to the tip, one segment after another, each fading out (so the whole grown vine is seen, then melts away
	/// along its length). Hits along the segments that have not faded.
	/// </summary>
	public class VineTip : SpellBolt
	{
		public const int Segments = 16;

		/// <summary>Ticks between two segments starting to dissolve, and how long one takes to fade.</summary>
		const float DissolveStep = 1.5f, DissolveTicks = 12f;

		public const int Linger = (int)(Segments * DissolveStep + DissolveTicks) + 2;

		/// <summary>Ticks since the vine stopped growing (-1 while it grows).</summary>
		int sinceGrown = -1;

		List<Vector2> points;
		int grown;

		protected override int BaseSize => 12;
		protected override int BasePierce => 999;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.tileCollide = false;
			Projectile.timeLeft = Segments + Linger;
		}

		protected override void Steer() {
			points ??= new List<Vector2> { Projectile.Center };
			if (grown < Segments && Projectile.velocity != Vector2.Zero) {
				grown++;
				points.Add(Projectile.Center + Projectile.velocity);
			}
			else {
				Projectile.velocity = Vector2.Zero;
				sinceGrown++;
				// a puff where each segment begins to melt
				int k = (int)(sinceGrown / DissolveStep) + 1;
				if (sinceGrown % DissolveStep < 1f && k < points.Count && !Main.dedServ)
					InkPixels.Burst((points[k - 1] + points[k]) / 2f, 4, 1.2f, Style, Ink, -Vector2.UnitY, 1.4f, 24);
			}
			RiseDust();
		}

		/// <summary>Vanilla glowing dust in the spell colour drifting up from the stem; drawn under the vine (see <see cref="VineLayer"/>).</summary>
		void RiseDust() {
			if (Main.dedServ || points == null)
				return;
			var ink = Ink;
			for (int i = 1; i < points.Count; i++) {
				float fade = Alpha(i);
				if (fade <= 0f || !Main.rand.NextBool(4))
					continue;
				var at = Vector2.Lerp(points[i - 1], points[i], Main.rand.NextFloat()) + Main.rand.NextVector2Circular(4f, 4f) * Width;
				var d = Dust.NewDustPerfect(at, DustID.RainbowMk2, new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), -Main.rand.NextFloat(0.8f, 2.4f)),
					0, ink, Main.rand.NextFloat(0.6f, 1.1f) * fade);
				d.noGravity = true;
				d.fadeIn = 0.4f;
			}
		}

		/// <summary>Only the segment grown this tick: the older ones have cut their tiles already.</summary>
		protected override void CutPlants() {
			if (points != null && points.Count > 1 && sinceGrown < 0)
				PlantCutter.Line(Projectile, points[^2], points[^1], 12f * Width);
		}

		protected override Vector2 EndPoint => points != null && points.Count > 0 ? points[^1] : Projectile.Center;

		/// <summary>Visibility of segment i (1..): whole while growing, then fading from the base to the tip.</summary>
		float Alpha(int i) => sinceGrown < 0 ? 1f : 1f - MathHelper.Clamp((sinceGrown - (i - 1) * DissolveStep) / DissolveTicks, 0f, 1f);

		protected override bool Touches(Rectangle target) {
			if (points == null)
				return false;
			float half = 6f * Width;
			for (int i = 1; i < points.Count; i++) {
				if (Alpha(i) < 0.5f)
					continue;
				var a = points[i - 1];
				var b = points[i];
				float _ = 0f;
				if (Collision.CheckAABBvLineCollision(target.TopLeft(), target.Size(), a, b, 2f * half, ref _))
					return true;
			}
			return false;
		}

		protected override void Trail(Color ink) {
			if (points == null || points.Count == 0 || Projectile.velocity == Vector2.Zero)
				return;
			InkPixels.Burst(points[^1], 3, 1.5f, Style, ink, life: 22);
		}

		public override void OnKill(int timeLeft) {
			if (points != null && points.Count > 0 && !Main.dedServ)
				InkPixels.Burst(points[^1], 6, 1.4f, Style, Ink, -Vector2.UnitY, 1.4f, 26);
		}

		const string Art = "ArcaneSyntax/Glyphs/Tier2/Forms/Vine/VineSegment";
		const int ArtW = 8, ArtH = 12;

		/// <summary>Drawn by <see cref="VineLayer"/> after the dust, so the rising dust stays behind the vine.</summary>
		public override bool PreDraw(ref Color lightColor) => false;

		/// <summary>
		/// One sprite per segment (<c>VineSegment.png</c>: frame 0 the stem with a thorn, frame 1 the tip; grey art tinted by the
		/// spell colour, the user redraws it), thorns alternating sides, a faint glow behind.
		/// </summary>
		internal void DrawVine() {
			if (points == null || points.Count < 2)
				return;
			var ink = Ink;
			float scale = 2f * Width;
			for (int i = 1; i < points.Count; i++) {
				float fade = Alpha(i);
				if (fade <= 0f)
					continue;
				var a = points[i - 1];
				var b = points[i];
				var mid = (a + b) / 2f;
				bool tip = i == points.Count - 1;
				SoftGlow.Draw(mid, ink * (0.3f * fade), 8f * GlowWidth);
				InkSprite.Draw(Art, mid, ink, (b - a).ToRotation(), scale, alpha: fade, halo: 0.3f,
					frame: new Rectangle(tip ? ArtW : 0, 0, ArtW, ArtH),
					effects: i % 2 == 0 ? Microsoft.Xna.Framework.Graphics.SpriteEffects.None : Microsoft.Xna.Framework.Graphics.SpriteEffects.FlipVertically);
			}
		}
	}

	/// <summary>Draws the vines after the dust (vanilla draws dust over projectiles), so their rising dust stays behind them.</summary>
	internal class VineLayer : Terraria.ModLoader.ModSystem
	{
		public override void Load() => Terraria.On_Main.DrawDust += Draw;

		static void Draw(Terraria.On_Main.orig_DrawDust orig, Main self) {
			orig(self);
			bool any = false;
			foreach (var p in Main.ActiveProjectiles)
				if (p.ModProjectile is VineTip) {
					any = true;
					break;
				}
			if (!any)
				return;
			var sb = Main.spriteBatch;
			sb.Begin(Microsoft.Xna.Framework.Graphics.SpriteSortMode.Deferred, Microsoft.Xna.Framework.Graphics.BlendState.AlphaBlend, Main.DefaultSamplerState,
				Microsoft.Xna.Framework.Graphics.DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			foreach (var p in Main.ActiveProjectiles)
				if (p.ModProjectile is VineTip vine)
					vine.DrawVine();
			sb.End();
		}
	}
}
