using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Forms.Singularity
{
	/// <summary>
	/// Singularity (tier-5 form): a black sphere grows in front of the book, flies to the cursor, swells, pulls enemies in
	/// for about a second hitting them every few ticks at <see cref="PulseDamage"/>, then bursts for <see cref="BurstDamage"/>.
	/// Pulls everything except bosses and unmovable creatures; frequent pulses run only light (<see cref="EffectGlyph.Rapid"/>)
	/// effects, the whole chain fires on the burst. Split spreads spheres around the cursor, Radius enlarges the zone,
	/// Extend pulls longer, Accelerate flies faster, Homing steers toward an enemy near the target, Shatter adds shards on
	/// the burst. Allies in the zone get blessings (healing on the burst). Flight and drawing: <see cref="SingularityOrb"/>.
	/// </summary>
	public class SingularityForm : FormGlyph
	{
		public override int Tier => 5;
		public override int ManaCost => 20;
		public override int CastWeight => 2;
		public override int UseTime => 45;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Ally | SpellTarget.Tile | SpellTarget.Point;
		public override AugmentStat AcceptedAugments => AugmentStat.Split | AugmentStat.Radius | AugmentStat.Duration | AugmentStat.Speed | AugmentStat.Homing | AugmentStat.Shatter;
		public override int PlaceholderIcon => ItemID.NebulaArcanum;
		public override Color InkColor => new(190, 110, 255);

		/// <summary>Chain damage multipliers: the pull pulse on everyone in the zone (every <see cref="SingularityOrb.PulseEvery"/> ticks) and the burst.</summary>
		public const float PulseDamage = 1.7f, BurstDamage = 4.5f;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.NebulaArcanum);

		public override void Cast(SpellCast cast) {
			var stats = cast.Spell.FormStats;
			cast.InFlight = true;
			cast.DamageScale *= stats.SpreadPenalty;
			cast.DigChance *= stats.SpreadPenalty;
			int parts = GlyphStats.SplitParts(stats.Split);
			for (int i = 0; i < parts; i++) {
				// Split: the first sphere goes to the cursor, the rest in a ring around it
				var offset = parts == 1 ? Vector2.Zero : (MathHelper.TwoPi * i / parts).ToRotationVector2() * 90f;
				SingularityOrb.Spawn(cast, offset, stats);
			}
		}
	}
}
