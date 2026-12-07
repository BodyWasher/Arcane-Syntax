using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Needle
{
	/// <summary>
	/// Copy of the vanilla Razorpine (item 1930, projectile 336). As in vanilla (Player.ItemCheck_Shoot): each shot is 2-4 needles; the n-th deviates by rand(-35..35) x 0.025 x n from a velocity vector of 12 and spawns ahead of the player by 1.75 x (count - n) vector lengths, so the fan stretches forward.
	/// Each needle carries the whole chain at <see cref="NeedleDamage"/>. Split doubles each.
	/// </summary>
	public class NeedleForm : FormGlyph
	{
		public override int Tier => 4;
		public override int ManaCost => 2;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 8;   // vanilla 8
		public override int ScrollBurst => 30;   // a scroll fires half a second of volleys
		public override int PlaceholderIcon => ItemID.Razorpine;
		public override Color InkColor => new(120, 210, 130);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments;

		/// <summary>Vanilla speed per update (2 updates per tick: 24 px/tick).</summary>
		public const float Speed = 12f;

		/// <summary>Damage of each needle (about 3 needles per shot: ~165% per 8 ticks).</summary>
		public const float NeedleDamage = 0.55f;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Razorpine);

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			var stats = SpellBolt.Prepare(cast);
			cast.DamageScale *= NeedleDamage;
			cast.DigChance *= NeedleDamage;   // a rapid form digs by area: one pickaxe hit per block with its per-hit share
			var baseVelocity = dir * Speed;
			int count = 2 + Main.rand.Next(3);
			int perNeedle = GlyphStats.SplitParts(stats.Split);
			for (int n = 0; n < count; n++) {
				float jitter = 0.025f * n;
				var v = baseVelocity + new Vector2(Main.rand.Next(-35, 36), Main.rand.Next(-35, 36)) * jitter;
				v = v.SafeNormalize(dir) * Speed;
				var from = player.Center + baseVelocity * (count - n) * 1.75f;
				if (!Collision.CanHitLine(player.Center, 0, 0, from, 0, 0))
					from = player.Center;   // do not spawn behind a wall
				for (int k = 0; k < perNeedle; k++) {
					var kv = perNeedle > 1 ? v.RotatedBy((k - (perNeedle - 1) / 2f) * 0.08f) : v;
					var bolt = SpellBolt.Spawn<NeedleBolt>(cast, from, kv, stats);
					bolt?.StartAt(Main.rand.Next(0, 10 * (n + 1)));
				}
			}
			SoundEngine.PlaySound(SoundID.Item39, player.Center);
		}
	}
}
