using System.Collections.Generic;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Forms.Trap
{
	/// <summary>
	/// Trap: a rune lies on the ground under the cursor (at most 20 tiles down) and fires the chain at 175% on the first
	/// creature that steps on it. Lives 10 s (+5 s per Extend); no limit on how many (user). Split lays more runes
	/// side by side.
	/// </summary>
	public class TrapForm : FormGlyph
	{
		public override int ManaCost => 1;
		public override SpellTarget Produces => SpellTarget.Creature;
		public override int UseTime => 24;
		public override int PlaceholderIcon => ItemID.RedPressurePlate;
		public override Color InkColor => new(200, 120, 255);
		public override AugmentStat AcceptedAugments => AugmentStat.Split | AugmentStat.Radius | AugmentStat.Duration | AugmentStat.Pierce;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Spike, 10).AddIngredient(ItemID.FallenStar);

		public const float Damage = 1.75f;
		/// <summary>No game limit (user); only a guard so a held button cannot fill the projectile table.</summary>
		public const int MaxTraps = 60;
		public const int DownTiles = 20;
		public const int RangeTiles = 30;

		public override bool CanCast(SpellCast cast) => Vector2.Distance(cast.Caster.Center, cast.Aim) <= RangeTiles * 16f;

		public override void Cast(SpellCast cast) {
			var stats = SpellBolt.Prepare(cast);
			cast.DamageScale *= Damage;
			cast.InFlight = false;
			int parts = GlyphStats.SplitParts(stats.Split);
			for (int i = 0; i < parts; i++) {
				var at = Ground(cast.Aim + new Vector2((i - (parts - 1) / 2f) * 40f, 0f));
				var rune = SpellBolt.Spawn<TrapRune>(cast, at, Vector2.Zero, stats);
				if (rune != null)
					TrapRune.Keep(rune.Projectile);
			}
			SoundEngine.PlaySound(SoundID.Item8 with { Pitch = -0.3f }, cast.Aim);
		}

		/// <summary>The floor under a point (rune center just above it), or the point itself when there is no floor near.</summary>
		static Vector2 Ground(Vector2 at) {
			var t = at.ToTileCoordinates();
			for (int y = t.Y; y < t.Y + DownTiles; y++)
				if (WorldGen.InWorld(t.X, y + 1, 2) && Floor(t.X, y + 1) && !WorldGen.SolidTile(t.X, y))
					return new Vector2(at.X, (y + 1) * 16f - 6f);
			return at;
		}

		/// <summary>Something a creature can stand on: a solid or sloped block, or a platform (platforms are not "solid").</summary>
		static bool Floor(int x, int y) {
			var tile = Main.tile[x, y];
			return WorldGen.SolidOrSlopedTile(x, y) || (tile.HasTile && !tile.IsActuated && Main.tileSolidTop[tile.TileType]);
		}
	}

	/// <summary>The rune: does not move, does not hit blocks, waits for a creature.</summary>
	public class TrapRune : SpellBolt
	{
		static readonly Queue<int> traps = new();

		/// <summary>At most <see cref="TrapForm.MaxTraps"/> runes of the local player; the oldest goes out.</summary>
		public static void Keep(Projectile p) {
			// drop runes that already went out: their slot may now hold a newer one of ours
			var alive = new Queue<int>();
			foreach (int id in traps) {
				var q = Main.projectile[id];
				if (q.active && q.ModProjectile is TrapRune && q.owner == p.owner && q.whoAmI != p.whoAmI)
					alive.Enqueue(id);
			}
			alive.Enqueue(p.whoAmI);
			traps.Clear();
			foreach (int id in alive)
				traps.Enqueue(id);
			while (traps.Count > TrapForm.MaxTraps)
				Main.projectile[traps.Dequeue()].Kill();
		}

		protected override int BaseSize => 28;
		protected override bool TriggersAtEnd => false;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.tileCollide = false;
			Projectile.timeLeft = Seconds * 60;
			Projectile.height = 14;
		}

		public const int Seconds = 10, SecondsPerExtend = 5;

		protected override void OnExtend(int count) => Projectile.timeLeft += SecondsPerExtend * 60 * count;

		/// <summary>Ticks since the rune was laid (it draws itself in over <see cref="ArmTicks"/>).</summary>
		int age;

		/// <summary>0..1: how close an enemy is (the rune wakes up: spins faster, glows brighter).</summary>
		float alert;

		const int ArmTicks = 24;

		protected override void Steer() {
			Projectile.velocity = Vector2.Zero;
			age++;
			bool near = false;
			foreach (var npc in Main.ActiveNPCs)
				if (SpellCast.CanTarget(npc) && Vector2.Distance(npc.Center, Projectile.Center) < 8f * 16f) {
					near = true;
					break;
				}
			alert = MathHelper.Clamp(alert + (near ? 0.08f : -0.04f), 0f, 1f);
		}

		protected override void Trail(Color ink) {
			if (age < ArmTicks || !Main.rand.NextBool(alert > 0.5f ? 3 : 8))
				return;
			// motes rising from the rim, as if the ground over the rune smoulders
			float a = Main.rand.NextFloat(MathHelper.TwoPi);
			var at = Projectile.Center + new Vector2(System.MathF.Cos(a) * RimX, System.MathF.Sin(a) * RimY);
			InkSparks.Spawn(at, new Vector2(0f, -0.5f - alert), ink, 0.7f, InkSparks.Motion.Float, glow: true);
		}

		protected override void OnStrike(NPC npc) {
			// the rune snaps shut: a column of pixels shoots up from it
			InkPixels.Burst(Projectile.Center, 34, 6f, Style, Ink, -Vector2.UnitY, 0.6f, 26);
			InkPixels.Burst(Projectile.Center, 18, 3f, Style, Ink, life: 20);
		}

		float RimX => 15f * Width;
		const float RimY = 4.5f;

		static Rectangle One => new(0, 0, 1, 1);

		/// <summary>A 2x2 art pixel in world space, snapped to the 2 px grid, drawn additively.</summary>
		static void Px(Vector2 world, Color c, float size = 2f) {
			var p = world - Main.screenPosition;
			p = new Vector2((float)System.Math.Floor(p.X / 2f) * 2f, (float)System.Math.Floor(p.Y / 2f) * 2f);
			c.A = 0;
			Main.EntitySpriteDraw(Terraria.GameContent.TextureAssets.MagicPixel.Value, p, One, c, 0f, Vector2.Zero, size, SpriteEffects.None, 0f);
		}

		/// <summary>
		/// The rune: a flat ellipse of dashes lying on the ground (the back half dimmer, it is "behind"), a smaller ring turning the
		/// other way inside it, a diamond sigil hovering over the middle and a faint column of light. It draws itself in, spins
		/// faster and burns brighter while an enemy is near, and flickers out in its last second.
		/// </summary>
		public override bool PreDraw(ref Color lightColor) {
			var ink = Ink;
			var hot = Color.Lerp(ink, Color.White, 0.55f);
			float time = Main.GlobalTimeWrappedHourly;
			float arm = MathHelper.Clamp(age / (float)ArmTicks, 0f, 1f);
			float fade = Projectile.timeLeft < 60 ? Projectile.timeLeft / 60f * (0.6f + 0.4f * (Projectile.timeLeft / 3 % 2)) : 1f;
			float pulse = 0.8f + 0.2f * System.MathF.Sin(time * (3f + 6f * alert) + Projectile.whoAmI);
			float bright = fade * pulse * (0.75f + 0.5f * alert);
			var c = Projectile.Center;

			// glow pooled on the ground and a faint column over it
			SoftGlow.DrawFlat(c, ink * (0.35f * bright * arm), RimX * 1.3f, RimY * 2.2f);
			SoftGlow.DrawFlat(c - new Vector2(0f, 18f), ink * (0.10f * bright * arm * (0.5f + alert)), RimX * 0.6f, 26f);

			// outer ring of dashes
			const int Dots = 44;
			float spin = time * (0.6f + 2.4f * alert);
			for (int k = 0; k < Dots; k++) {
				if (k > Dots * arm)
					break;
				float a = MathHelper.TwoPi * k / Dots + spin;
				if ((k + (int)(time * 6f)) % 6 == 0)
					continue;   // gaps that run round the ring
				var p = c + new Vector2(System.MathF.Cos(a) * RimX, System.MathF.Sin(a) * RimY);
				bool back = System.MathF.Sin(a) < 0f;
				Px(p, (back ? ink * 0.55f : hot) * bright);
			}
			// inner ring, turning the other way
			const int Inner = 20;
			for (int k = 0; k < Inner; k++) {
				if (k > Inner * arm || k % 3 == 1)
					continue;
				float a = MathHelper.TwoPi * k / Inner - spin * 1.4f;
				var p = c + new Vector2(System.MathF.Cos(a) * RimX * 0.5f, System.MathF.Sin(a) * RimY * 0.5f);
				Px(p, ink * (0.8f * bright));
			}
			// diamond sigil over the middle
			if (arm >= 1f) {
				float bob = System.MathF.Sin(time * 2f + Projectile.whoAmI) * 1.5f - 7f - 3f * alert;
				var top = c + new Vector2(0f, bob);
				foreach (var (dx, dy) in new[] { (0, -6), (-2, -4), (2, -4), (-4, -2), (4, -2), (-2, 0), (2, 0), (0, 2), (0, -2) })
					Px(top + new Vector2(dx, dy), (dx == 0 && dy == -2 ? Color.White : hot) * bright);
				SoftGlow.Draw(top - new Vector2(0f, 2f), ink * (0.4f * bright), 7f);
			}
			return false;
		}
	}
}
