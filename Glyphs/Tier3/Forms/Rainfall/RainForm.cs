using System.Collections.Generic;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier3.Forms.Rainfall
{
	/// <summary>
	/// Rain: a cloud gathers 8 tiles above the cursor (lower under a ceiling) and for 15 s (+5 s per Extend) drops a drop every
	/// 20 ticks; each drop carries the chain at 45% (fewer, stronger drops: small hits melt against armor). At most 3 clouds per caster, the oldest goes. Split: more drops per tick.
	/// </summary>
	public class RainForm : FormGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 4;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 30;
		public override int PlaceholderIcon => ItemID.NimbusRod;
		public override Color InkColor => new(150, 190, 255);
		public override AugmentStat AcceptedAugments => AugmentStat.Split | AugmentStat.Radius | AugmentStat.Duration | AugmentStat.Pierce | AugmentStat.Homing | AugmentStat.Shatter;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.NimbusRod);

		public const float DropDamage = 0.45f;
		public const int DropEvery = 20;
		public const int Seconds = 15;
		public const int SecondsPerExtend = 5;
		public const int MaxClouds = 3;
		public const int HeightTiles = 8;

		public override void Cast(SpellCast cast) {
			var stats = SpellBolt.Prepare(cast);
			cast.DamageScale *= DropDamage;
			cast.DigChance *= DropDamage;   // a rapid form digs by area: one pickaxe hit per block with its per-hit share
			var at = CloudSpot(cast.Aim);
			int id = Projectile.NewProjectile(cast.Source, at, Vector2.Zero, ModContent.ProjectileType<RainCloud>(), 0, 0f, cast.Caster.whoAmI,
				Pack(cast.Spell.Ink), 1f + 0.5f * stats.Radius, 60 * (Seconds + SecondsPerExtend * stats.Duration));
			var cloud = Main.projectile[id];
			if (cloud.ModProjectile is RainCloud rc)
				rc.Arm(cast, stats);
			RainCloud.Keep(cloud);
			SoundEngine.PlaySound(SoundID.Item66 with { Volume = 0.5f }, at);
		}

		static Vector2 CloudSpot(Vector2 aim) {
			var t = aim.ToTileCoordinates();
			int y = t.Y;
			for (int k = 0; k < HeightTiles; k++) {
				if (!WorldGen.InWorld(t.X, y - 1, 10) || WorldGen.SolidTile(t.X, y - 1))
					break;
				y--;
			}
			return new Vector2(aim.X, y * 16f + 8f);
		}

		static float Pack(Color c) => (c.R << 16) | (c.G << 8) | c.B;
	}

	/// <summary>The cloud: drops <see cref="RainDrop"/> bolts with the form's augments (Split: more per tick).</summary>
	public class RainCloud : ModProjectile
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.RainCloudRaining}";

		static readonly Queue<int> clouds = new();

		public static void Keep(Projectile p) {
			// drop runes that already went out: their slot may now hold a newer one of ours
			var alive = new Queue<int>();
			foreach (int id in clouds) {
				var q = Main.projectile[id];
				if (q.active && q.ModProjectile is RainCloud && q.owner == p.owner && q.whoAmI != p.whoAmI)
					alive.Enqueue(id);
			}
			alive.Enqueue(p.whoAmI);
			clouds.Clear();
			foreach (int id in alive)
				clouds.Enqueue(id);
			while (clouds.Count > RainForm.MaxClouds)
				Main.projectile[clouds.Dequeue()].Kill();
		}

		SpellCast cast;
		GlyphStats stats;
		int clock;

		Color Ink {
			get {
				int rgb = (int)Projectile.ai[0];
				return new Color((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
			}
		}

		float Size => Projectile.ai[1] <= 0f ? 1f : Projectile.ai[1];

		public void Arm(SpellCast spellCast, GlyphStats formStats) {
			cast = spellCast.Fork();
			stats = formStats;
			stats.Split = stats.SplitII = 0;   // Split is drops per tick here, already priced in the damage
			parts = GlyphStats.SplitParts(formStats.Split);
		}

		int parts = 1;

		public override void SetStaticDefaults() => Main.projFrames[Type] = 6;

		public override void SetDefaults() {
			Projectile.width = 54;
			Projectile.height = 28;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 900;
		}

		public override void AI() {
			if (clock == 0 && Projectile.ai[2] > 0f)
				Projectile.timeLeft = (int)Projectile.ai[2];   // lifetime with Extend, the same on every client
			clock++;
			if (++Projectile.frameCounter > 8) {
				Projectile.frameCounter = 0;
				Projectile.frame = (Projectile.frame + 1) % 6;
			}
			Lighting.AddLight(Projectile.Center, Ink.ToVector3() * 0.3f);
			if (Projectile.owner != Main.myPlayer || cast == null || clock % RainForm.DropEvery != 0)
				return;
			for (int i = 0; i < parts; i++) {
				var from = Projectile.Center + new Vector2(Main.rand.NextFloat(-22f, 22f) * Size, 10f);
				SpellBolt.Spawn<RainDrop>(cast, from, new Vector2(0f, 9f), stats);
			}
		}

		public override bool PreDraw(ref Color lightColor) {
			var tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
			var frame = tex.Frame(1, 6, 0, Projectile.frame);
			float fade = Projectile.timeLeft < 30 ? Projectile.timeLeft / 30f : 1f;
			var ink = Ink;
			var tint = Color.Lerp(lightColor, ink, 0.55f) * fade;
			Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, frame, tint, 0f, frame.Size() / 2f, Size, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
			SoftGlow.DrawFlat(Projectile.Center, ink * (0.25f * fade), 34f * Size, 16f * Size);
			return false;
		}
	}

	/// <summary>A drop: falls with gravity, goes out on the first creature or block.</summary>
	public class RainDrop : SpellBolt
	{
		protected override int BaseSize => 8;
		protected override float DrawScale => 0.6f;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.timeLeft = 120;
		}

		protected override void Steer() => Projectile.velocity.Y = System.Math.Min(Projectile.velocity.Y + 0.2f, 16f);

		protected override void Trail(Color ink) {
			if (Main.rand.NextBool(2))
				InkSparks.Spawn(Projectile.Center, Vector2.Zero, ink, 0.7f * DustSize);
		}
	}
}
