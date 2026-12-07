using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Forms.Tentacles
{
	/// <summary>
	/// Tentacles: a copy of the Shadowflame Hex Doll. 3 shadow tentacles per cast (Split doubles): one straight at the cursor, two
	/// thrown off to the side; each curls under an acceleration that grows every update, through blocks, through 3 creatures at
	/// 60%, and shrinks away in about 15 ticks. Drawn only by thick glowing dust in the spell colour, like the vanilla one.
	/// </summary>
	public class TentaclesForm : FormGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 2;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Point;
		public override int UseTime => 21;
		public override int PlaceholderIcon => ItemID.ShadowFlameHexDoll;
		public override Color InkColor => new(160, 80, 220);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments | AugmentStat.Duration;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.ShadowFlameHexDoll);

		public const int Count = 3;
		public const float Damage = 0.6f;

		/// <summary>Start speed per update (3 updates per tick), as the Hex Doll.</summary>
		public const float Speed = 9f;

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var stats = SpellBolt.Prepare(cast);
			cast.DamageScale *= Damage;
			cast.DigChance *= Damage;   // a rapid form digs by area: one pickaxe hit per block with its per-hit share
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			int count = Count * GlyphStats.SplitParts(stats.Split);
			for (int i = 0; i < count; i++) {
				// vanilla: the aim times 4 plus a random unit vector, so most fly off to a side; the first one goes straight
				var v = dir * 4f;
				if (i > 0)
					v += Main.rand.NextVector2Unit();
				var bolt = SpellBolt.Spawn<Tentacle>(cast, player.Center + dir * 10f, v.SafeNormalize(dir) * Speed, stats);
				bolt?.Curl(Main.rand.NextFloat(0.01f, 0.08f) * Main.rand.NextFromList(-1f, 1f), Main.rand.NextFloat(0.01f, 0.08f) * Main.rand.NextFromList(-1f, 1f));
			}
			SoundEngine.PlaySound(SoundID.Item103 with { Volume = 0.6f, Pitch = -0.2f }, player.Center);
		}
	}

	/// <summary>
	/// One tentacle (vanilla aiStyle 91): the velocity gains a curl that grows 5% every update (speed capped), the body shrinks
	/// from full to nothing and sheds dust that trails behind it. The curl rides in ai[2] (two signed bytes, x1000) for other clients.
	/// </summary>
	public class Tentacle : SpellBolt
	{
		Vector2 curl;
		float age, ageRate = 1f, maxSpeed;

		protected override int BaseSize => 16;
		protected override int BasePierce => 2;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.tileCollide = false;
			Projectile.timeLeft = 600;   // ends by shrinking (age), not by time
			Projectile.extraUpdates = 2;
		}

		/// <summary>Sets the curl (vanilla ai[0], ai[1]): its acceleration per update.</summary>
		public void Curl(float x, float y) {
			int qx = (int)System.Math.Round(x * 1000f) + 128, qy = (int)System.Math.Round(y * 1000f) + 128;
			Projectile.ai[2] = qx * 256 + qy;
			Projectile.netUpdate = true;
		}

		void ReadCurl() {
			int packed = (int)Projectile.ai[2];
			curl = new Vector2((packed / 256 - 128) / 1000f, (packed % 256 - 128) / 1000f);
		}

		/// <summary>Extend: shrinks slower, so it flies further (+33% per Extend).</summary>
		protected override void OnExtend(int count) => ageRate = 1f / (1f + 0.33f * count);

		/// <summary>A tentacle that hit a creature does not fire again where it fades out; one that hit nothing still does.</summary>
		bool struck;

		protected override void OnStrike(NPC npc) => struck = true;

		protected override bool TriggersAtEnd => !struck;

		/// <summary>Body size 1 to 0 over the life.</summary>
		float Scale => 1f - age;

		protected override void Steer() {
			if (curl == Vector2.Zero && Projectile.ai[2] > 0f)
				ReadCurl();
			if (maxSpeed <= 0f)
				maxSpeed = System.Math.Max(16f, Projectile.velocity.Length() * 1.6f);   // Accelerate raises the cap too
			age += (age < 0.1f ? 0.01f : 0.025f) * ageRate;
			if (age >= 0.95f) {
				EndFlight();
				Projectile.Kill();
				return;
			}
			Projectile.velocity += curl * 1.5f;
			if (Projectile.velocity.Length() > maxSpeed)
				Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * maxSpeed;
			curl *= 1.05f;
		}

		/// <summary>The vanilla Hex Doll dust: up to 10 per update while it shrinks, thrown back along the flight, bigger when young.</summary>
		protected override void Trail(Color ink) {
			if (Main.dedServ)
				return;
			float scale = Scale;
			var dark = Color.Lerp(ink, Color.Black, 0.45f);
			for (int i = 0; i < scale * 8f * DustSize; i++) {
				var at = Projectile.Center + Main.rand.NextVector2Circular(Projectile.width, Projectile.height) * 0.25f;
				var d = Dust.NewDustPerfect(at, DustID.RainbowMk2, Main.rand.NextVector2Circular(1f, 1f) * 0.1f - Projectile.velocity * (1.3f - scale),
					100, Main.rand.NextBool(3) ? dark : ink, (1.1f + scale * 0.75f) * DustSize);
				d.noGravity = true;
			}
		}

		public override bool PreDraw(ref Color lightColor) => false;
	}
}
