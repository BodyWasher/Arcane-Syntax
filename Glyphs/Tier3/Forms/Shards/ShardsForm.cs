using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Forms.Shards
{
	/// <summary>
	/// Like Crystal Storm: a burst of 5 small fast shards (one every 3 ticks) with a spread; they slow to a stop (~45 tiles) and pop. Paid in damage: each shard deals 35%, ignoring 5 defense.
	/// Split doubles each shot of the burst (each shard another x0.7: 10 at 24.5%).
	/// </summary>
	public class ShardsForm : FormGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 2;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 20;
		public override int PlaceholderIcon => ItemID.CrystalStorm;
		public override Color InkColor => new(255, 140, 230);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments | AugmentStat.Duration;   // Extend: lives longer

		public const int Count = 5;

		/// <summary>Ticks between shards of the burst.</summary>
		public const int Interval = 3;
		public const float Speed = 14f;
		public const float Spread = 0.12f;

		/// <summary>Damage of each shard (the price of the free form).</summary>
		public const float ShardDamage = 0.35f;

		/// <summary>Small sharp shards ignore a little defense: many small hits otherwise lose most of their damage to armor.</summary>
		public const int ArmorPenetration = 5;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.CrystalShard, 10);

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			var stats = SpellBolt.Prepare(cast);
			cast.DamageScale *= ShardDamage;
			cast.DigChance *= ShardDamage;   // a rapid form digs by area: one pickaxe hit per block with its per-hit share
			cast.ArmorPenetration += ArmorPenetration;
			int perShot = GlyphStats.SplitParts(stats.Split);
			for (int i = 0; i < Count; i++) {
				if (i == 0)
					Shot(cast, dir, stats, perShot);
				else
					SpellScheduler.After(i * Interval, () => Shot(cast, dir, stats, perShot));
			}
		}

		/// <summary>One shot of the burst: from where the player is now, in the original direction.</summary>
		static void Shot(SpellCast cast, Vector2 dir, GlyphStats stats, int count) {
			var player = cast.Caster;
			if (!player.active || player.dead)
				return;
			for (int i = 0; i < count; i++) {
				var v = dir.RotatedBy(Main.rand.NextFloat(-Spread, Spread)) * Speed * Main.rand.NextFloat(0.85f, 1.15f);
				// from in front of the book: from the centre a later shot of the burst came out of the body or behind a running player
				SpellBolt.Spawn<ShardBolt>(cast, player.Center + dir * 20f + player.velocity, v, stats);
			}
			SoundEngine.PlaySound(SoundID.Item101 with { Volume = 0.35f, MaxInstances = 3 }, player.Center);
		}
	}
}
