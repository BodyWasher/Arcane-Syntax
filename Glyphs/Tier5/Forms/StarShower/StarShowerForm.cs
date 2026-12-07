using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Forms.StarShower
{
	/// <summary>
	/// Star Shower (tier-5 form): each cast is a volley of <see cref="Stars"/> stars that fall very fast from above in a
	/// fan, all passing through the cursor point and on beyond it. Stars fire <see cref="Gap"/> ticks apart, left to right;
	/// the next volley goes right to left, with slightly random angles. Each star runs the chain at <see cref="StarDamage"/>
	/// on every creature on its path (once per star), so a target at the cursor takes the whole volley; a miss does nothing.
	/// Split adds stars to the same fan and the volley's damage (+10% per Split) is shared among all stars; Radius widens the hit, Accelerate
	/// speeds the fall. Flight and drawing: <see cref="ShowerStar"/>.
	/// </summary>
	public class StarShowerForm : FormGlyph
	{
		public override int Tier => 5;
		public override int ManaCost => 6;
		public override int CastWeight => 2;
		public override int UseTime => 20;
		public override SpellTarget Produces => SpellTarget.Creature;   // a star that misses does nothing
		public override AugmentStat AcceptedAugments => AugmentStat.Split | AugmentStat.Radius | AugmentStat.Speed;
		public override int PlaceholderIcon => ItemID.StarWrath;
		public override Color InkColor => new(255, 214, 120);

		/// <summary>Stars per volley, ticks between stars, damage of each.</summary>
		public const int Stars = 5, Gap = 2;
		public const float StarDamage = 0.75f;

		/// <summary>Fan step between neighbouring stars (rad) and angle jitter.</summary>
		const float FanStep = 0.15f, Jitter = 0.04f;

		/// <summary>Per player: whether the next volley runs right to left (alternates).</summary>
		static readonly bool[] reverse = new bool[Main.maxPlayers + 1];

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.StarWrath);

		public override void Cast(SpellCast cast) {
			var stats = cast.Spell.FormStats;
			cast.InFlight = true;
			int lines = Stars * GlyphStats.SplitParts(stats.Split);
			// the volley's damage is shared among all stars, plus Split's usual bonus (110 / 120 / 130%): every star passes
			// the cursor, so Split must not also take its per-part cut (that charged it twice and halved the volley)
			float otherCuts = stats.SpreadPenalty / stats.SplitPenalty;   // Radius etc.
			float splitTotal = 1f + GlyphStats.SplitBonus * System.Math.Min(stats.Split, 3);
			cast.DamageScale *= StarDamage * otherCuts * splitTotal * Stars / lines;
			cast.DigChance *= stats.SpreadPenalty;
			int who = cast.Caster.whoAmI;
			bool back = reverse[who];
			reverse[who] = !back;
			// the fan has the same width for any star count; with Split (10 stars) the volley lasts exactly until the next
			// cast, so a left-to-right wave is followed at once by a right-to-left one (an endless wave). With more stars
			// the volley stretches to the cast time.
			float step = FanStep * (Stars - 1) / System.Math.Max(1, lines - 1);
			float gap = System.Math.Min(Gap, (float)cast.Spell.UseTimeFor(cast.Book.FreeWeight) / lines);
			if (lines <= Stars * 2)
				gap = Gap;
			for (int i = 0; i < lines; i++) {
				int k = back ? lines - 1 - i : i;
				float angle = (k - (lines - 1) / 2f) * step + Main.rand.NextFloat(-Jitter, Jitter);
				ShowerStar.Spawn(cast, cast.Aim, angle, i * gap, stats);
			}
		}
	}
}
