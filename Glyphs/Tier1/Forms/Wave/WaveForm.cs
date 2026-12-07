using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Forms.Wave
{
	/// <summary>
	/// Wave: a crescent beam like the Terra Blade's, slower, flies to the cursor for about 1.75 s (~60 tiles) and fades; it goes through one
	/// creature (hits two) at 95%.
	/// </summary>
	public class WaveForm : FormGlyph
	{
		public override int ManaCost => 1;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 22;
		public override int PlaceholderIcon => ItemID.TerraBlade;
		public override Color InkColor => new(120, 230, 150);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.FallenStar, 2).AddRecipeGroup(RecipeGroupID.Wood, 20);

		public const float Speed = 9f;
		public const float Damage = 0.95f;

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			cast.DamageScale *= Damage;
			SpellBolt.Fire<WaveBeam>(cast, player.Center + dir * 16f, dir * Speed);
			SoundEngine.PlaySound(SoundID.Item60 with { Pitch = 0.3f, Volume = 0.6f }, player.Center);
		}
	}

	/// <summary>
	/// The crescent: wide, goes through one creature, fades in the last third of its life. A grey pixel-art sprite tinted in the
	/// spell colour (<see cref="InkSprite"/>, <c>WaveBeam.png</c>, the user's art) with fading afterimages behind it. After its
	/// last hit it brakes and fades out; a block stops it dead and it fades there, like the Terra Blade beam.
	/// </summary>
	public class WaveBeam : SpellBolt
	{
		/// <summary>About 950 px of flight (user, 2026-12-04: 2.5x further, a bit faster).</summary>
		public const int Life = 105;

		/// <summary>Ticks of the fade after the last hit or a block.</summary>
		const int DieTicks = 20;

		/// <summary>Grey crescent, 16x32, convex side to the right (the flight direction), drawn at 2 world px per art px.</summary>
		const string Art = "ArcaneSyntax/Glyphs/Tier1/Forms/Wave/WaveBeam";

		const int Afterimages = 5;

		protected override int BaseSize => 26;
		protected override int BasePierce => 1;

		float rot;

		/// <summary>Spent (ai[2] = 1, synced): no more hits, brakes, fades in <see cref="DieTicks"/>.</summary>
		bool Dying => Projectile.ai[2] == 1f;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.timeLeft = Life;
		}

		float Fade => Dying ? System.Math.Clamp(Projectile.timeLeft / (float)DieTicks, 0f, 1f) : System.Math.Clamp(Projectile.timeLeft / (Life / 3f), 0f, 1f);

		void Die() {
			if (Dying)
				return;
			Projectile.ai[2] = 1f;
			Projectile.timeLeft = System.Math.Min(Projectile.timeLeft, DieTicks);
			Projectile.netUpdate = true;
		}

		protected override void OnLastHit() => Die();

		protected override bool Touches(Rectangle target) => !Dying && base.Touches(target);

		protected override bool TriggersAtEnd => !Dying;

		public override bool OnTileCollide(Vector2 oldVelocity) {
			if (TryBounce(oldVelocity))
				return false;
			if (!Dying)
				ImpactTile(oldVelocity);
			rot = oldVelocity.ToRotation();
			Die();
			Projectile.velocity = Vector2.Zero;
			Projectile.tileCollide = false;
			return false;
		}

		protected override void Steer() {
			if (Dying)
				Projectile.velocity *= 0.86f;
			if (Projectile.velocity.LengthSquared() > 0.01f)
				rot = Projectile.velocity.ToRotation();
		}

		protected override void Trail(Color ink) {
			if (Dying || !Main.rand.NextBool(3))
				return;
			// sparks shed from the tips
			var dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
			float side = Main.rand.NextBool() ? 1f : -1f;
			var at = Projectile.Center + dir.RotatedBy(MathHelper.PiOver2) * side * 26f * Width - dir * 12f * Width;
			InkSparks.Spawn(at, -Projectile.velocity * 0.15f, ink * Fade, 0.8f);
		}

		public override bool PreDraw(ref Color lightColor) {
			var ink = Ink;
			float fade = Fade;
			float scale = 2f * Width;
			// afterimages straight back from where the crescent is drawn now, one step apart (recorded positions lagged a step behind
			// the sprite); they close up as it brakes
			for (int i = Afterimages; i >= 1; i--) {
				float a = 0.45f * (1f - i / (float)(Afterimages + 1)) * fade;
				InkSprite.Draw(Art, Projectile.Center - Projectile.velocity * TailUpdates(i), ink, rot, scale, alpha: a, halo: 0f);
			}
			SoftGlow.Draw(Projectile.Center + rot.ToRotationVector2() * 6f * Width, ink * (0.35f * fade), 22f * GlowWidth);
			InkSprite.Draw(Art, Projectile.Center, ink, rot, scale, alpha: fade, halo: 0.6f);
			return false;
		}
	}
}
