using System.Collections.Generic;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier2.Forms.Ring
{
	/// <summary>
	/// Ring: a ring of light rushes out from where the caster stood when casting to about 12 tiles (+4 per Radius, each ring a
	/// little bigger or smaller at random), braking to a stop, and fires the chain at 125% on every creature it reaches, each
	/// once. It stays where it was cast and does not follow the caster. Terrain effects (Dig, biome conversion) run over the whole
	/// disk it sweeps, weaker, like an effect Radius (<see cref="Common.TerrainSweep"/>). The look is Starborn's Purifying Wave in the spell colour.
	/// </summary>
	public class RingForm : FormGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 2;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile;

		/// <summary>On blocks only terrain effects run (over the swept disk); placing ones (water, torches, ice) would fire on
		/// every block of it, so they do nothing here.</summary>
		public override bool Ignores(EffectGlyph effect) => (effect.Targets & SpellTarget.Creature) == 0 && !effect.ShapesTerrain;
		public override bool CentersOnCaster => false;
		public override int UseTime => 30;
		public override int PlaceholderIcon => ItemID.CelestialMagnet;
		public override Color InkColor => new(200, 180, 255);
		public override AugmentStat AcceptedAugments => AugmentStat.Radius | AugmentStat.Speed;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Lens, 5).AddIngredient(ItemID.FallenStar, 5);

		public const float Damage = 1.25f;
		public const float BaseTiles = 12f;
		public const float TilesPerRadius = 4f;

		/// <summary>Each ring's size varies by up to this share either way.</summary>
		public const float SizeJitter = 0.1f;

		public override void Cast(SpellCast cast) {
			var stats = cast.Spell.FormStats;
			cast.DamageScale *= Damage * stats.SpreadPenalty;
			cast.DigChance *= stats.SpreadPenalty * Common.TerrainSweep.Chance;
			var player = cast.Caster;
			float radius = 16f * (BaseTiles + TilesPerRadius * stats.Radius) * (1f + Main.rand.NextFloat(-SizeJitter, SizeJitter));
			var at = player.Center;   // where the caster stands now; the ring stays there
			int id = Projectile.NewProjectile(cast.Source, at, Vector2.Zero, ModContent.ProjectileType<RingWave>(), 0, 0f, player.whoAmI,
				Pack(cast.Spell.Ink), radius, stats.Speed);
			if (Main.projectile[id].ModProjectile is RingWave wave)
				wave.Arm(cast);
			SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -0.4f, Volume = 0.6f }, at);
		}

		static float Pack(Color c) => (c.R << 16) | (c.G << 8) | c.B;
	}

	/// <summary>The ring: grows for <see cref="Grow"/> ticks (fast out, braking), then fades where it stopped. Stays where it was cast.</summary>
	public class RingWave : ModProjectile
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.WoodenArrowFriendly}";

		const int Grow = 30, Fade = 18;
		const float BandWidth = 64f;

		static Asset<Effect> shader;
		static Asset<Texture2D> noise;
		static Texture2D pixel;

		SpellCast cast;
		HashSet<int> hit;
		int age;
		float seed;

		Color Ink {
			get {
				int rgb = (int)Projectile.ai[0];
				return new Color((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
			}
		}

		float MaxRadius => Projectile.ai[1] <= 0f ? 192f : Projectile.ai[1];

		/// <summary>Accelerate: the ring gets there faster.</summary>
		int GrowTicks => System.Math.Max(10, (int)(Grow / (1f + 0.5f * Projectile.ai[2])));

		float GrowT => System.Math.Min(1f, age / (float)GrowTicks);
		float FadeT => System.Math.Clamp((age - GrowTicks) / (float)Fade, 0f, 1f);
		float Radius => MaxRadius * (1f - System.MathF.Pow(1f - GrowT, 3f));

		public void Arm(SpellCast spellCast) {
			cast = spellCast.Fork();
			hit = new HashSet<int>();
		}

		/// <summary>How far out the ring has cut grass and cobwebs (owner only).</summary>
		float cutRadius;

		public override void SetDefaults() {
			Projectile.width = Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 120;
		}

		public override void AI() {
			if (age == 0)
				seed = Main.rand.NextFloat(10f);
			age++;
			if (age > GrowTicks + Fade) {
				Projectile.Kill();
				return;
			}
			Lighting.AddLight(Projectile.Center, Ink.ToVector3() * 0.5f);
			if (age > GrowTicks || Projectile.owner != Main.myPlayer || cast == null)
				return;
			float r = Radius;
			Common.PlantCutter.Band(Projectile, Projectile.Center, cutRadius, r);
			// terrain effects over the band swept this tick: in the end the whole disk, each block once, like an effect Radius
			Common.TerrainSweep.Run(cast, Common.TerrainSweep.Band(Projectile.Center, cutRadius, r));
			cutRadius = r;
			foreach (var npc in Main.ActiveNPCs) {
				if (!SpellCast.CanTarget(npc) || hit.Contains(npc.whoAmI) || SpellCast.Reach(npc, Projectile.Center) > r)
					continue;
				hit.Add(npc.whoAmI);
				cast.HitNPC(npc);
				using (Core.Net.FxMirror.Record())
					InkPixels.Burst(npc.Center, 24, 5f, cast.Spell.Style, Ink, npc.Center - Projectile.Center, 1.6f, 26);
			}
		}

		public override bool PreDraw(ref Color lightColor) {
			if (Main.dedServ)
				return false;
			shader ??= ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/RingBand", AssetRequestMode.ImmediateLoad);
			noise ??= ModContent.Request<Texture2D>("ArcaneSyntax/Assets/FX/CloudNoise", AssetRequestMode.ImmediateLoad);
			float r = Radius;
			float width = BandWidth * (0.45f + 0.55f * (1f - GrowT * GrowT)) * (1f - 0.6f * FadeT);
			float alpha = System.Math.Min(1f, GrowT / 0.08f) * (1f - FadeT * FadeT);
			if (alpha <= 0.01f || r < 4f)
				return false;
			var fx = shader.Value;
			float size = (r + 8f) * 2f;
			var ink = Ink;
			fx.Parameters["quadSize"]?.SetValue(size);
			fx.Parameters["radius"]?.SetValue(r);
			fx.Parameters["width"]?.SetValue(System.Math.Min(width, r));
			fx.Parameters["alpha"]?.SetValue(alpha);
			fx.Parameters["time"]?.SetValue(age / 60f);
			fx.Parameters["ink"]?.SetValue(ink.ToVector3());
			fx.Parameters["rim"]?.SetValue(Color.Lerp(ink, Color.White, 0.75f).ToVector3());
			fx.Parameters["seed"]?.SetValue(seed);
			fx.Parameters["noiseTex"]?.SetValue(noise.Value);
			var sb = Main.spriteBatch;
			sb.End();
			sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, fx, Main.GameViewMatrix.TransformationMatrix);
			if (pixel == null) {
				pixel = new Texture2D(Main.graphics.GraphicsDevice, 1, 1);
				pixel.SetData(new[] { Color.White });
			}
			sb.Draw(pixel, Projectile.Center - Main.screenPosition, null, Color.White, 0f, new Vector2(0.5f), size, SpriteEffects.None, 0f);
			sb.End();
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			return false;
		}
	}
}
