using System;
using System.Collections.Generic;
using ArcaneSyntax.Core.Glyphs;
using Terraria.Localization;

namespace ArcaneSyntax.Core.Spells
{
	/// <summary>
	/// The book: glyph tier, chain length, number of spells (pages) and power, the damage multiplier of all effects
	/// (the book acts as the weapon; there is one Harm glyph in the game). Mana does not grow with the book.
	/// </summary>
	public readonly record struct BookLimits(int Tier, int Slots, int Pages, float Power = 1f, int Crit = 0)
	{
		/// <summary>
		/// Mana discount of the book's spells: Novice 0, Apprentice 10%, Mage 20%, Archmage 30%, Greatest Wizard 40%
		/// (late-stage vanilla weapons spend less mana per damage).
		/// </summary>
		public float ManaDiscount => ManaDiscountFor(Tier);

		public static float ManaDiscountFor(int tier) => tier switch { <= 1 => 0f, 2 => 0.1f, 3 => 0.2f, 4 => 0.3f, _ => 0.4f };

		/// <summary>
		/// Chain weight the book does not count for cast speed: Novice 1, Apprentice 1, Mage 3, Archmage 5, Greatest Wizard 7;
		/// higher books cast long chains as fast as vanilla staves of their stage.
		/// </summary>
		public int FreeWeight => FreeWeightFor(Tier);

		public static int FreeWeightFor(int tier) => tier switch { <= 1 => 1, 2 => 1, 3 => 3, 4 => 5, _ => 7 };

		/// <summary>
		/// Hidden cast speed of the book: Novice and Apprentice cast 25% faster, the higher books 10%, so the early tiers keep
		/// up with the staves of their stage without raising power (the even x1-x2-x4-x7-x11 ladder stays). Not shown as a stat.
		/// </summary>
		public float CastSpeed => Tier <= 2 ? 1.25f : 1.1f;

		/// <summary>A scroll is longer than the book it was written with.</summary>
		public const int ScrollExtraSlots = 4;

		/// <summary>A scroll costs half the mana (on top of the book's discount).</summary>
		public const float ScrollManaFactor = 0.5f;

		/// <summary>Limits of a scroll written with this book: same tier and power, chain +4, one page.</summary>
		public BookLimits ForScroll => this with { Slots = Slots + ScrollExtraSlots, Pages = 1 };
	}

	public enum SpellError
	{
		None,
		Empty,
		Missing,
		FormFirst,
		OneForm,
		NeedEffect,
		TooManyAugments,
		TierLocked,
		NotLearned,
		OnlyOnce,
		TooLong,
		TooManyRepeats,
	}

	/// <summary>Result of a check: the error and the index of the glyph where it happened (-1: the whole chain).</summary>
	public readonly record struct SpellCheck(SpellError Error, int Index, Glyph Glyph = null, Glyph Target = null)
	{
		public bool Ok => Error == SpellError.None;

		public static readonly SpellCheck Fine = new(SpellError.None, -1);

		public string Text() => Language.GetTextValue("Mods.ArcaneSyntax.Errors." + Error,
			Glyph?.DisplayName.Value ?? "", Target?.DisplayName.Value ?? "");
	}

	/// <summary>
	/// The one place where a chain is validated; the editor and the cast call the same methods.
	/// </summary>
	public static class SpellRules
	{
		/// <param name="complete">True: a finished spell (for casting); false: an unfinished chain in the editor
		/// (an empty chain or no effect is not yet an error).</param>
		public static SpellCheck Check(IReadOnlyList<Glyph> chain, BookLimits book, Func<Glyph, bool> isKnown, bool complete) {
			if (chain.Count == 0)
				return complete ? new SpellCheck(SpellError.Empty, -1) : SpellCheck.Fine;
			if (chain.Count > book.Slots)
				return new SpellCheck(SpellError.TooLong, book.Slots);

			bool hasEffect = false;
			var once = new System.Collections.Generic.Dictionary<string, int>();
			var repeats = new Dictionary<Glyph, int>();
			int amplifies = 0;             // Amplify count in the whole spell
			Glyph target = null;           // last non-augment: augments attach to it
			GlyphStats targetStats = default;

			for (int i = 0; i < chain.Count; i++) {
				var g = chain[i];
				if (g == null)
					return new SpellCheck(SpellError.Missing, i);
				if (g.BookTier > book.Tier)
					return new SpellCheck(SpellError.TierLocked, i, g);
				if (isKnown != null && !isKnown(g))
					return new SpellCheck(SpellError.NotLearned, i, g);
				if (g.OncePerSpell != null) {
					int n = once.GetValueOrDefault(g.OncePerSpell) + 1;
					once[g.OncePerSpell] = n;
					if (n > g.MaxPerSpell)
						return new SpellCheck(g.MaxPerSpell <= 1 ? SpellError.OnlyOnce : SpellError.TooManyRepeats, i, g);
				}

				switch (g.Kind) {
					case GlyphKind.Form:
						if (i != 0)
							return new SpellCheck(SpellError.OneForm, i, g);
						break;
					case GlyphKind.Effect:
						if (i == 0)
							return new SpellCheck(SpellError.FormFirst, i, g);
						repeats.TryGetValue(g, out int seen);
						int max = ((EffectGlyph)g).MaxRepeats;
						if (seen >= max)
							return new SpellCheck(max <= 1 ? SpellError.OnlyOnce : SpellError.TooManyRepeats, i, g);
						repeats[g] = seen + 1;
						hasEffect = true;
						break;
					case GlyphKind.Augment:
						if (i == 0)
							return new SpellCheck(SpellError.FormFirst, i, g);
						// an augment that means nothing to the glyph on its left is still placed (grey, does nothing), see DoesNothing
						var stat = ((AugmentGlyph)g).Stat;
						// an "II" takes two places of its pair's limit (otherwise Radius x3 + Radius II x3 would be 9)
						bool tooMany = stat switch {
							AugmentStat.Radius or AugmentStat.RadiusII => targetStats.Radius + (stat == AugmentStat.RadiusII ? 2 : 1) > target.MaxAugmentsPerStat,
							AugmentStat.Pierce or AugmentStat.PierceII => targetStats.Pierce + (stat == AugmentStat.PierceII ? 2 : 1) > target.MaxAugmentsPerStat,
							AugmentStat.Speed or AugmentStat.SpeedII => targetStats.Speed + (stat == AugmentStat.SpeedII ? 2 : 1) > target.MaxAugmentsPerStat,
							AugmentStat.Power or AugmentStat.PowerII => targetStats.Power + (stat == AugmentStat.PowerII ? 2 : 1) > target.MaxAugmentsPerStat,
							AugmentStat.Split or AugmentStat.SplitII => targetStats.Split + (stat == AugmentStat.SplitII ? 2 : 1) > target.MaxAugmentsPerStat,
							AugmentStat.Economy => targetStats.Economy >= 1,   // halves the price once
							_ => targetStats.Get(stat) >= target.MaxAugmentsPerStat,
						};
						if (tooMany)
							return new SpellCheck(SpellError.TooManyAugments, i, g, target);
						// Amplify is limited like damage effects: at most three per spell (not per glyph); Amplify II counts as one of the three
						if ((stat == AugmentStat.Power || stat == AugmentStat.PowerII) && ++amplifies > MaxAmplifyPerSpell)
							return new SpellCheck(SpellError.TooManyRepeats, i, g);
						targetStats.Add(stat);
						continue;
				}

				target = g;
				targetStats = default;
			}

			if (complete && !hasEffect)
				return new SpellCheck(SpellError.NeedEffect, -1);
			return SpellCheck.Fine;
		}

		/// <summary>
		/// The glyph at <paramref name="index"/> is placed but does nothing (shown grey, not forbidden): an augment the glyph on its left
		/// does not understand (Accelerate on Harm), or an effect with no target of the form (Dig with Self).
		/// </summary>
		public static bool DoesNothing(IReadOnlyList<Glyph> chain, int index) {
			if (index <= 0 || index >= chain.Count || chain[index] == null || chain[0] is not FormGlyph form)
				return false;
			GlyphStats formStats = default;
			Glyph owner = form;
			for (int i = 1; i < index; i++) {
				if (chain[i] is AugmentGlyph a) {
					if (owner == form && form.Accepts(a.Stat)) {
						formStats.Add(a.Stat);
					}
				}
				else if (chain[i] != null)
					owner = chain[i];
			}
			return chain[index] switch {
				AugmentGlyph aug => !owner.Accepts(aug.Stat),
				EffectGlyph fx => (fx.Targets & form.ProducesWith(formStats)) == 0 || form.Ignores(fx),
				_ => false,
			};
		}

		/// <summary>Whether a glyph can be appended to the end of an unfinished chain.</summary>
		public static SpellCheck CheckAppend(IReadOnlyList<Glyph> chain, Glyph glyph, BookLimits book, Func<Glyph, bool> isKnown) {
			var next = new List<Glyph>(chain) { glyph };
			return Check(next, book, isKnown, complete: false);
		}

		/// <summary>Amplify count in the whole spell.</summary>
		public const int MaxAmplifyPerSpell = 3;

		/// <summary>
		/// Spell mana: the sum of glyph costs, but a repeated augment on one glyph costs twice the previous. Amplify is counted
		/// across the whole spell (1, 2, 4) wherever it stands. Effect repeats pay in damage, not mana.
		/// </summary>
		public static int ManaCost(IReadOnlyList<Glyph> chain) {
			int sum = 0;
			int amplifies = 0;
			int ownerCost = 0;   // mana of the glyph the augments attach to (Economy halves it)
			var counts = new Dictionary<AugmentStat, int>();
			var repeats = new Dictionary<Glyph, int>();
			foreach (var g in chain) {
				if (g == null)
					continue;
				if (g is AugmentGlyph { Stat: AugmentStat.Economy } && !counts.ContainsKey(AugmentStat.Economy)) {
					counts[AugmentStat.Economy] = 1;
					sum += g.ManaCost - ownerCost / 2;
					continue;
				}
				if (g is AugmentGlyph a) {
					int n;
					if (a.Stat == AugmentStat.Power || a.Stat == AugmentStat.PowerII) {
						n = amplifies++;   // Amplify II is on the same 1, 2, 4 ladder (at its own price)
					}
					else {
						var key = a.Stat switch {
							AugmentStat.RadiusII => AugmentStat.Radius,
							AugmentStat.PierceII => AugmentStat.Pierce,
							AugmentStat.SpeedII => AugmentStat.Speed,
							AugmentStat.SplitII => AugmentStat.Split,
							_ => a.Stat,
						};
						counts.TryGetValue(key, out n);
						counts[key] = n + 1;
					}
					sum += g.ManaCost << System.Math.Min(n, 8);
				}
				else {
					counts.Clear();   // a new glyph starts its own augment counts
					int cost = g.ManaCost;
					if (g.RepeatDoublesMana) {
						repeats.TryGetValue(g, out int seen);
						repeats[g] = seen + 1;
						cost <<= System.Math.Min(seen, 8);   // the same potion again: 2x, then 4x
					}
					sum += cost;
					ownerCost = cost;
				}
			}
			return sum;
		}
	}
}
