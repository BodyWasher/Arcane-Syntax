using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Daggers
{
	/// <summary>
	/// Daggers (the user's design): each cast a glowing dagger appears behind the caster, fading in while it turns round to
	/// face the cursor, waits a moment and flies at the cursor at 80%. Fast casts make a stream of daggers. No built-in homing.
	/// </summary>
	public class DaggersForm : FormGlyph
	{
		public override int Tier => 4;
		public override int ManaCost => 2;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 8;
		public override int PlaceholderIcon => ItemID.MagicDagger;
		public override Color InkColor => new(190, 220, 255);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.MagicDagger).AddIngredient(ItemID.Ectoplasm, 3);

		public const float Damage = 0.8f;
		public const float Speed = 22f;

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var stats = SpellBolt.Prepare(cast);
			cast.DamageScale *= Damage;
			cast.DigChance *= Damage;   // a rapid form digs by area: one pickaxe hit per block with its per-hit share
			int count = GlyphStats.SplitParts(stats.Split);
			for (int i = 0; i < count; i++) {
				var offset = new Vector2(-player.direction * Main.rand.NextFloat(14f, 30f), Main.rand.NextFloat(-34f, -8f));
				var dagger = SpellBolt.Spawn<Dagger>(cast, player.Center + offset, Vector2.Zero, stats);
				dagger?.Hold(offset);
			}
			SoundEngine.PlaySound(SoundID.Item8 with { Pitch = 0.6f, Volume = 0.4f, MaxInstances = 4 }, player.Center);
		}
	}

	/// <summary>A dagger: held behind the caster while it fades in and turns, then thrown at the cursor.</summary>
	public class Dagger : SpellBolt
	{
		public const int HoldTicks = 14;
		public const int FadeTicks = 10;

		Vector2 offset;
		int held;
		float spin;   // extra turn left over while appearing
		float rot;

		/// <summary>
		/// A held dagger spawns standing still; one that spawns moving (a Shatter shard) flies at once from where it spawned.
		/// Read from the synced velocity on the first update, so every client agrees.
		/// </summary>
		bool holding = true, decided;

		bool Flying => !holding || held >= HoldTicks;

		protected override int BaseSize => 16;

		/// <summary>Placeholder blade size (user: bigger daggers).</summary>
		const float Scale = 1.5f;

		/// <summary>Dagger art is fine-pixel like the Slash blade (82 px long): drawn below 1:1, not with fat pixels.</summary>
		const float ArtScale = 0.7f;

		public void Hold(Vector2 fromPlayer) {
			offset = fromPlayer;
			spin = Main.rand.NextBool() ? MathHelper.Pi : -MathHelper.Pi;
			Projectile.tileCollide = false;
		}

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.timeLeft = HoldTicks + 60;
		}

		protected override void Steer() {
			var owner = Main.player[Projectile.owner];
			if (!decided) {
				decided = true;
				holding = Projectile.velocity == Vector2.Zero;
			}
			if (Flying) {
				rot = Projectile.velocity.ToRotation();
				return;
			}
			held++;
			if (Projectile.owner != Main.myPlayer)
				return;
			Projectile.Center = owner.Center + offset;
			Projectile.velocity = Vector2.Zero;
			float aim = (Main.MouseWorld - Projectile.Center).ToRotation();
			float k = System.Math.Min(1f, held / (float)FadeTicks);
			rot = aim + spin * (1f - k) * (1f - k);
			Projectile.ai[2] = rot;
			if (held == HoldTicks) {
				Projectile.velocity = aim.ToRotationVector2() * DaggersForm.Speed * SpeedMultiplier;
				Projectile.tileCollide = !PhaseAugment;
				SoundEngine.PlaySound(SoundID.Item1 with { Pitch = 0.5f, Volume = 0.5f, MaxInstances = 4 }, Projectile.Center);
			}
			Projectile.netUpdate = true;
		}

		protected override bool Touches(Rectangle target) => Flying && base.Touches(target);

		protected override bool TriggersAtEnd => true;

		/// <summary>Recent positions for the ribbon trail (like Spirit's), recorded only in flight; created in AI, not in a field initializer.</summary>
		System.Collections.Generic.List<Vector2> trail;
		const int TrailLength = 12;
		static readonly System.Collections.Generic.List<Vector2> drawn = new();

		/// <summary>The user's dagger art when it exists (grey, point to the right, tinted by <see cref="InkSprite"/>); until then a blade of glows.</summary>
		const string Art = "ArcaneSyntax/Glyphs/Tier4/Forms/Daggers/Dagger";

		protected override void Trail(Color ink) {
			if (!Flying)
				return;
			trail ??= new System.Collections.Generic.List<Vector2>();
			trail.Insert(0, Projectile.Center);
			if (trail.Count > TrailLength)
				trail.RemoveAt(trail.Count - 1);
			if (Main.rand.NextBool(2))
				InkSparks.Spawn(Projectile.Center - Projectile.velocity * 0.5f + Main.rand.NextVector2Circular(3f, 3f), -Projectile.velocity * 0.1f,
					Color.Lerp(ink, Color.White, 0.4f) * 0.7f, 0.8f);
		}

		public override bool PreDraw(ref Color lightColor) {
			var ink = Ink;
			float a = Flying ? 1f : System.Math.Min(1f, held / (float)FadeTicks);
			float r = Flying ? Projectile.velocity.ToRotation() : (Projectile.owner == Main.myPlayer ? rot : Projectile.ai[2]);
			var dir = r.ToRotationVector2();
			// ribbon from the pommel back along the flight; its head sits where the dagger is drawn now (points are written before the step)
			if (Flying && trail is { Count: >= 1 }) {
				drawn.Clear();
				var pommel = Projectile.Center - dir * (20f * Scale);
				drawn.Add(pommel);
				foreach (var p in trail)
					if (Vector2.DistanceSquared(p - dir * (20f * Scale), drawn[^1]) > 1f)
						drawn.Add(p - dir * (20f * Scale));
				if (drawn.Count >= 2)
					Ribbons.Draw(drawn, t => 3.5f * Width * System.MathF.Pow(1f - t, 1.4f), ink, 0.8f, Main.GlobalTimeWrappedHourly * 4f + Projectile.whoAmI);
			}
			if (Terraria.ModLoader.ModContent.HasAsset(Art)) {
				InkSprite.Draw(Art, Projectile.Center, ink, r, ArtScale * Width, alpha: a, halo: 0.5f);
				return false;
			}
			// placeholder until the user's dagger art: a hollow blade of glows (bright edge, dim middle)
			for (int k = 0; k <= 8; k++) {
				float t = k / 8f;
				var p = Projectile.Center + dir * (16f - 34f * t) * Scale;
				float w = (t < 0.75f ? 1f : 0.5f) * Scale;
				SoftGlow.Draw(p, ink * (0.6f * a), 5f * w);
				SoftGlow.Draw(p, Color.Lerp(ink, Color.White, 0.6f) * (0.4f * a), 2f * Scale);
			}
			SoftGlow.Draw(Projectile.Center + dir * 16f * Scale, Color.White * (0.7f * a), 3f * Scale);
			return false;
		}
	}
}
