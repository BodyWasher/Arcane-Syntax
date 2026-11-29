using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Starsong
{
	/// <summary>
	/// Inspired by Stellar Tune: a star arcs up and out and arrives at the target on a curve (Catmull-Rom from the player in ~0.5 s), through blocks, hitting everyone on the way. The target is the cursor (random +-1.5 tiles, at most 44 tiles), no homing.
	/// Triggers at the target point at the end of the arc. Each cast fires two stars on different arcs; Split multiplies them.
	/// </summary>
	public class StarsongForm : FormGlyph
	{
		public override int Tier => 4;
		public override int ManaCost => 7;   // two stars per cast
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;   // popping in a block, it hits it (digs)
		public override int UseTime => 10;
		public override int PlaceholderIcon => ItemID.SparkleGuitar;
		public override Color InkColor => new(255, 120, 200);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments & ~(AugmentStat.Bounce | AugmentStat.Phase | AugmentStat.Homing | AugmentStat.Ricochet | AugmentStat.Fuse);   // the star follows a fixed arc through blocks and lives at most 30 ticks

		/// <summary>Star damage: it flies through walls and crowds, so it pays in damage.</summary>
		public const float StarDamage = 0.7f;

		public const float MaxReach = 700f;

		/// <summary>Stars per cast (Split multiplies).</summary>
		public const int StarsPerCast = 2;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.EmpressButterfly);   // Prismatic Lacewing
			recipe.AddIngredient(ItemID.Ectoplasm, 5);
		}

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var target = PickTarget(cast.Aim, player.Center);
			var digAt = Clamp(cast.Aim, player.Center);   // digs exactly under the cursor, no spread
			var stats = SpellBolt.Prepare(cast);
			cast.DamageScale *= StarDamage;
			int count = GlyphStats.SplitParts(stats.Split) * StarsPerCast;
			float dist = (target - player.Center).Length();
			for (int i = 0; i < count; i++) {
				// arc: random direction in the upper half circle, not too flat
				var arc = Main.rand.NextVector2CircularEdge(1f, 1f);
				if (arc.Y > 0f)
					arc.Y = -arc.Y;
				if (System.Math.Abs(arc.Y) < 0.5f)
					arc.Y = -0.5f - Main.rand.NextFloat() * 0.5f;
				arc *= System.Math.Max(dist, 48f) * 2f;
				var star = SpellBolt.Spawn<StarsongBolt>(cast, player.Center, Vector2.UnitY, stats);
				star?.Aim(target, arc, digAt);
			}
			SoundEngine.PlaySound(SoundID.Item9 with { Pitch = 0.3f, MaxInstances = 3 }, player.Center);
		}

		/// <summary>A point near the cursor, like vanilla Stellar Tune without enemy choice.</summary>
		static Vector2 PickTarget(Vector2 aim, Vector2 from) => Clamp(aim + Main.rand.NextVector2Circular(24f, 24f), from);

		static Vector2 Clamp(Vector2 point, Vector2 from) {
			var reach = point - from;
			if (reach.Length() > MaxReach)
				point = from + reach.SafeNormalize(Vector2.UnitX) * MaxReach;
			return point;
		}
	}
}
