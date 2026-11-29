using System.Linq;
using System.Collections.Generic;
using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;

namespace ArcaneSyntax.Core.Spells
{
	public readonly record struct EffectEntry(EffectGlyph Glyph, GlyphStats Stats);

	/// <summary>
	/// A validated chain parsed for casting: the form with its augments and the effects with theirs. An augment always
	/// attaches to the glyph on its left; whatever acts to the right is a flow effect (<see cref="FlowEffect"/>).
	/// </summary>
	public sealed class CompiledSpell
	{
		public FormGlyph Form { get; private init; }
		public GlyphStats FormStats { get; private init; }

		/// <summary>
		/// Form augments after Fuse: they apply later, in flight (the bolt splits, grows, speeds up after <c>SpellBolt.LateStageTicks</c>).
		/// Empty if there is no Fuse or nothing follows it.
		/// </summary>
		public GlyphStats FormLateStats { get; private init; }

		/// <summary>
		/// Homing placed after Shatter (in the form's augments): the shards home in too. Homing before Shatter steers only the bolt.
		/// </summary>
		public bool ShardsHome { get; private init; }
		public IReadOnlyList<EffectEntry> Effects { get; private init; }
		public int ManaCost { get; private init; }

		/// <summary>Chain weight for cast speed: the sum of <see cref="Glyph.CastWeight"/> (usually the glyph count).</summary>
		public int GlyphCount { get; private init; }

		/// <summary>
		/// The spell's bolts touch other players: the chain has an effect for an ally and the form can carry it
		/// (no Split or Radius). Otherwise bolts pass through friends.
		/// </summary>
		public bool HitsAllies => HelpsAllies || HarmsAllies;

		/// <summary>A beneficial effect for another player (buff): the bolt stops at an ally and hands it over.</summary>
		public bool HelpsAllies { get; private init; }

		/// <summary>A harmful effect for another player: the bolt hits them only with PvP (see <see cref="SpellCast.Reaches"/>).</summary>
		public bool HarmsAllies { get; private init; }

		/// <summary>Spell colour: that of the first effect that does something itself (Delay and Echo do not tint).</summary>
		public Color Ink => Effects.FirstOrDefault(e => e.Glyph is not FlowEffect).Glyph?.InkColor
			?? (Effects.Count > 0 ? Effects[0].Glyph.InkColor : Color.White);

		/// <summary>Spell material: taken from the same effect as the colour.</summary>
		public Visuals.InkStyle Style => Effects.FirstOrDefault(e => e.Glyph is not FlowEffect).Glyph?.InkStyle
			?? (Effects.Count > 0 ? Effects[0].Glyph.InkStyle : Visuals.InkStyle.Arcane);

		/// <summary>How many Delays in the chain delay something (empty ones do not speed up the cast).</summary>
		public int DelayCount { get; private init; }

		/// <summary>Every glyph beyond two slows the cast by 15%.</summary>
		public const float SlowdownPerGlyph = 0.15f;

		/// <summary>
		/// A Delay already delays the spell, so it speeds up the cast: each removes itself and one more glyph from the count
		/// (6 glyphs with one Delay cast like 4).
		/// </summary>
		public const int GlyphsFreedPerDelay = 2;

		/// <summary>
		/// Whether the glyph at <paramref name="index"/> delays anything: it is a delaying effect and another effect follows it.
		/// An empty trailing Delay does nothing and gives no speed.
		/// </summary>
		public static bool DelayMatters(IReadOnlyList<Glyph> chain, int index) {
			if (index <= 0 || index >= chain.Count || chain[index] is not FlowEffect { Postpones: true })
				return false;
			for (int i = index + 1; i < chain.Count; i++)
				if (chain[i] is EffectGlyph)
					return true;
			return false;
		}

		/// <summary>How many glyphs count for cast speed.</summary>
		public int WeightedCount => System.Math.Max(1, GlyphCount - GlyphsFreedPerDelay * DelayCount);

		/// <summary>Cast time given the chain length; <paramref name="freeWeight"/> is the weight the book does not count.</summary>
		/// <remarks>
		/// The book's free weight forgives only ordinary weight, not the weight of Heal (<see cref="Glyph.WeightIgnoresBook"/>);
		/// otherwise Heal would cost no speed on high books.
		/// </remarks>
		public int UseTimeFor(int freeWeight) => Form.IgnoresWeight ? Form.UseTimeWith(FormStats) : (int)(Form.UseTimeWith(FormStats) * (1f + SlowdownPerGlyph * SlowWeightFor(freeWeight)));

		/// <summary>Weight that slows the cast: beyond two, after the book's forgiveness, plus the weight of damage repeats.</summary>
		public int SlowWeightFor(int freeWeight) {
			int ordinary = WeightedCount - ExtraDamageWeight;
			int forgiven = System.Math.Min(freeWeight, System.Math.Max(0, ordinary - BookProofWeight));
			return System.Math.Max(0, ordinary - forgiven - 2) + ExtraDamageWeight;
		}

		/// <summary>Chain weight as the player sees it: everything the book did not forgive (2 of it is free).</summary>
		public int WeightFor(int freeWeight) {
			int ordinary = WeightedCount - ExtraDamageWeight;
			int forgiven = System.Math.Min(freeWeight, System.Math.Max(0, ordinary - BookProofWeight));
			return ordinary - forgiven + ExtraDamageWeight;
		}

		/// <summary>Weight the book's free weight does not forgive (Heal I-III).</summary>
		public int BookProofWeight { get; private init; }

		/// <summary>
		/// Weight of damage effects after the first: always slows the cast, bypassing the book's free weight and the "beyond two" threshold.
		/// </summary>
		public int ExtraDamageWeight { get; private init; }

		/// <summary>Builds the spell from a chain that has already passed <see cref="SpellRules.Check"/>.</summary>
		public static CompiledSpell From(IReadOnlyList<Glyph> chain) {
			var form = (FormGlyph)chain[0];
			GlyphStats formStats = default;
			var effects = new List<EffectEntry>();
			EffectGlyph current = null;
			var currentStats = new GlyphStats();
			formStats.SelfHoming = form.HomesBySelf;
			bool shatterSeen = false, shardsHome = false;   // Homing after Shatter: the shards home in
			GlyphStats lateStats = default;
			bool fused = false;   // after Fuse, form augments go to the late stage

			for (int i = 1; i < chain.Count; i++) {
				switch (chain[i]) {
					case EffectGlyph e:
						if (current != null)
							effects.Add(new EffectEntry(current, currentStats));
						current = e;
						// damage effects share one 100/50/25 ladder; the others count only their own repeats
						currentStats = new GlyphStats { Repeat = e.DealsDamage ? effects.Count(x => x.Glyph.DealsDamage) : effects.Count(x => x.Glyph == e) };
						break;
					case AugmentGlyph a:
						// a pale augment (the glyph on its left does not understand it) does nothing: no benefit and no damage cost
						if (current != null) {
							if (current.Accepts(a.Stat))
								currentStats.Add(a.Stat);
						}
						else if (form.Accepts(a.Stat)) {
							if (fused && a.Stat != AugmentStat.Fuse) {
								lateStats.Add(a.Stat);   // later, in flight (Fuse)
								break;
							}
							formStats.Add(a.Stat);
							if (a.Stat == AugmentStat.Fuse)
								fused = true;
							else if (a.Stat == AugmentStat.Shatter)
								shatterSeen = true;
							else if (a.Stat == AugmentStat.Homing && shatterSeen)
								shardsHome = true;
						}
						break;
				}
			}
			if (current != null)
				effects.Add(new EffectEntry(current, currentStats));

			return new CompiledSpell {
				Form = form,
				FormStats = formStats,
				FormLateStats = lateStats,
				ShardsHome = shardsHome,
				Effects = effects,
				ManaCost = SpellRules.ManaCost(chain),
				GlyphCount = chain.Sum(g => g.CastWeight),
				BookProofWeight = chain.Where(g => g.WeightIgnoresBook).Sum(g => g.CastWeight),
				ExtraDamageWeight = chain.OfType<EffectGlyph>().Where(g => g.DealsDamage).Skip(1).Sum(g => g.CastWeight),
				DelayCount = Enumerable.Range(0, chain.Count).Count(i => DelayMatters(chain, i)),
				HelpsAllies = (form.ProducesWith(formStats) & SpellTarget.Ally) != 0
					&& effects.Any(x => x.Glyph is not FlowEffect && !x.Glyph.Harmful && (x.Glyph.Targets & SpellTarget.Ally) != 0),
				HarmsAllies = (form.ProducesWith(formStats) & SpellTarget.Ally) != 0
					&& effects.Any(x => x.Glyph is not FlowEffect && x.Glyph.Harmful && (x.Glyph.Targets & SpellTarget.Ally) != 0),
			};
		}
	}
}
