using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Forms.Bouncer
{
	/// <summary>
	/// Bouncer: a ball with gravity (like Water Bolt or Flower of Fire) that bounces off floors and walls 6 times and fires the
	/// chain on every creature it touches (up to 5). On its last bounce it fires on the block. For caves and dungeon halls.
	/// </summary>
	public class BouncerForm : FormGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 2;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 20;
		public override int PlaceholderIcon => ItemID.WaterBolt;
		public override Color InkColor => new(90, 180, 255);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.WaterBolt);

		public const float Speed = 9f;

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			SpellBolt.Fire<BouncerBall>(cast, player.Center + dir * 14f, dir * Speed);
			SoundEngine.PlaySound(SoundID.Item21 with { Pitch = 0.2f }, player.Center);
		}
	}

	/// <summary>The ball: gravity, 6 own bounces (plus Bounce), goes through 4 creatures.</summary>
	public class BouncerBall : SpellBolt
	{
		public const int OwnBounces = 6;
		public const float Gravity = 0.25f;

		int bounces = OwnBounces;

		protected override int BaseSize => 14;
		protected override int BasePierce => 4;
		protected override float DrawScale => 1.5f;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.timeLeft = 300;
		}

		protected override void Steer() => Projectile.velocity.Y = System.Math.Min(Projectile.velocity.Y + Gravity, 14f);

		public override bool OnTileCollide(Vector2 oldVelocity) {
			if (TryBounce(oldVelocity))
				return false;
			if (bounces-- > 0) {
				if (Projectile.velocity.X != oldVelocity.X)
					Projectile.velocity.X = -oldVelocity.X;
				if (Projectile.velocity.Y != oldVelocity.Y)
					Projectile.velocity.Y = -oldVelocity.Y * 0.85f;
				SoundEngine.PlaySound(SoundID.Item10 with { Volume = 0.35f, Pitch = 0.4f, MaxInstances = 4 }, Projectile.Center);
				Burst(5);
				return false;
			}
			ImpactTile(oldVelocity);
			return true;
		}
	}
}
