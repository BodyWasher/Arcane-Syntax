using System;

namespace ArcaneSyntax.Core.Glyphs
{
	/// <summary>Glyph kind: form (how it is cast), effect (what it does), augment (how it changes the glyph before it).</summary>
	public enum GlyphKind
	{
		Form,
		Effect,
		Augment,
	}

	/// <summary>Where a glyph comes from.</summary>
	public enum GlyphSource
	{
		/// <summary>Known to the character from the start.</summary>
		Starter,
		/// <summary>Crafted (a glyph item made from an essence), then learned.</summary>
		Crafted,
		/// <summary>Found only: chests, drops. Not craftable.</summary>
		Found,
	}

	/// <summary>
	/// A stat an augment adds to the glyph before it. A glyph declares which stats it accepts
	/// (<see cref="Glyph.AcceptedAugments"/>), so effects know nothing about concrete augment classes.
	/// </summary>
	[Flags]
	public enum AugmentStat
	{
		None = 0,
		Power = 1 << 0,
		Split = 1 << 1,
		Pierce = 1 << 2,
		Radius = 1 << 3,
		Duration = 1 << 4,
		/// <summary>Bounce: a flying form bounces off walls.</summary>
		Bounce = 1 << 5,
		/// <summary>Lightning: after a hit an arc jumps to nearby creatures (on a form, the whole chain; on an effect, only that effect).</summary>
		Chain = 1 << 7,
		/// <summary>Homing: a flying form homes in on the nearest target.</summary>
		Homing = 1 << 8,
		/// <summary>Accelerate: a flying form is faster and goes further.</summary>
		Speed = 1 << 9,
		/// <summary>Phase: a flying form passes through blocks without hitting them.</summary>
		Phase = 1 << 10,
		/// <summary>Radius II: area of two Radius, damage cost of one. Accepted wherever Radius is.</summary>
		RadiusII = 1 << 12,
		/// <summary>Shatter: a flying bolt bursts into 3 shards on impact, each carrying the chain.</summary>
		Shatter = 1 << 14,
		/// <summary>Pierce II: two Pierce in one slot.</summary>
		PierceII = 1 << 16,
		/// <summary>Accelerate II: two Accelerate in one slot.</summary>
		SpeedII = 1 << 17,
		/// <summary>Amplify II: +100% in one slot (two Amplify), counted as one for the 3-per-spell limit.</summary>
		PowerII = 1 << 18,
		/// <summary>Split II: parts of two Splits (x4), damage like two Splits; it only saves a slot.</summary>
		SplitII = 1 << 19,
		/// <summary>Ricochet: after a hit the bolt flies to the next enemy (2 times per Ricochet).</summary>
		Ricochet = 1 << 21,
		/// <summary>Precision: +15% crit chance on the glyph to its left.</summary>
		Precision = 1 << 23,
		/// <summary>Economy: the glyph to its left costs half its mana and is 25% weaker.</summary>
		Economy = 1 << 24,
		/// <summary>Armor Break I-V: the glyph to its left ignores 5 / 12 / 20 / 30 / 45 defense (see <see cref="GlyphStats.ArmorBreakValues"/>).</summary>
		ArmorBreak = 1 << 25,
		ArmorBreakII = 1 << 26,
		ArmorBreakIII = 1 << 27,
		ArmorBreakIV = 1 << 28,
		ArmorBreakV = 1 << 29,
	}

	/// <summary>
	/// What a spell can land on. A form declares the targets it produces; an effect, the ones it acts on.
	/// </summary>
	[Flags]
	public enum SpellTarget
	{
		None = 0,
		Creature = 1 << 0,
		Tile = 1 << 1,
		Point = 1 << 2,
		Self = 1 << 3,
		/// <summary>Another player: a single flying form or Touch carries buffs to them; Self + Radius reaches everyone nearby.</summary>
		Ally = 1 << 4,
	}

	/// <summary>How many augments of each kind sit on one glyph.</summary>
	public struct GlyphStats
	{
		public int Power;
		public int Split;
		public int Pierce;
		public int Radius;
		public int Duration;
		public int Bounce;
		public int Chain;
		public int Homing;
		public int Speed;
		public int Phase;
		/// <summary>Radius II count (each already added 2 to <see cref="Radius"/>, but is paid as one).</summary>
		public int RadiusII;
		public int Shatter;
		/// <summary>The form steers itself (Nebula, Spirit): for Split this works like Homing, parts hit for 25%.</summary>
		public bool SelfHoming;
		/// <summary>Pierce II count (each already added 2 to <see cref="Pierce"/>).</summary>
		public int PierceII;
		/// <summary>Accelerate II count (each already added 2 to <see cref="Speed"/>).</summary>
		public int SpeedII;
		/// <summary>Amplify II count (each already added 2 to <see cref="Power"/>).</summary>
		public int PowerII;
		/// <summary>Split II count (each already added 2 to <see cref="Split"/>, but is paid as one).</summary>
		public int SplitII;
		public int Ricochet;
		public int Precision;
		public int Economy;
		/// <summary>Armor Break counts by level (I..V).</summary>
		public int ArmorBreak, ArmorBreakII, ArmorBreakIII, ArmorBreakIV, ArmorBreakV;

		/// <summary>Defense ignored by one Armor Break of each level.</summary>
		public static readonly int[] ArmorBreakLevels = { 5, 12, 20, 30, 45 };

		/// <summary>Crit chance added per Precision.</summary>
		public const float CritPerPrecision = 15f;

		/// <summary>Economy: damage of the glyph it makes cheaper.</summary>
		public const float EconomyDamage = 0.75f;

		/// <summary>Defense values of the Armor Breaks on this glyph, one per augment.</summary>
		public readonly System.Collections.Generic.IEnumerable<int> ArmorBreakValues {
			get {
				for (int i = 0; i < ArmorBreak; i++) yield return ArmorBreakLevels[0];
				for (int i = 0; i < ArmorBreakII; i++) yield return ArmorBreakLevels[1];
				for (int i = 0; i < ArmorBreakIII; i++) yield return ArmorBreakLevels[2];
				for (int i = 0; i < ArmorBreakIV; i++) yield return ArmorBreakLevels[3];
				for (int i = 0; i < ArmorBreakV; i++) yield return ArmorBreakLevels[4];
			}
		}

		/// <summary>
		/// Defense ignored from several sources (Crush, a form, Armor Breaks): the biggest counts in full, each next one at
		/// half the previous weight (Crush 20 + Armor Break III 20 = 30).
		/// </summary>
		public static int CombineArmor(System.Collections.Generic.IEnumerable<int> sources) {
			float total = 0f, weight = 1f;
			foreach (int v in System.Linq.Enumerable.OrderByDescending(sources, x => x)) {
				if (v <= 0)
					break;
				total += v * weight;
				weight *= 0.5f;
			}
			return (int)total;
		}

		/// <summary>
		/// Not an augment: the index of this effect among identical effects in the chain (0 is the first).
		/// A repeat hits weaker (<see cref="RepeatFalloff"/>). Set by <c>CompiledSpell</c>.
		/// </summary>
		public int Repeat;

		/// <summary>Repeat of the same effect: each one is half as strong.</summary>
		public const float RepeatFalloff = 0.5f;

		/// <summary>How many identical effects fit in one spell.</summary>
		public const int MaxRepeats = 3;

		/// <summary>Damage multiplier per repeat of an effect.</summary>
		public readonly float RepeatScale => MathF.Pow(RepeatFalloff, Repeat);

		/// <summary>Gentler repeat for force effects (Push, Launch): 100%, 75%, 50%.</summary>
		public readonly float GentleRepeatScale => MathF.Max(0.25f, 1f - 0.25f * Repeat);

		/// <summary>Amplify: +50% damage each (and strength where an effect computes strength as a number).</summary>
		public const float PowerPerAmplify = 0.5f;

		/// <summary>
		/// Split shares the damage among its parts with a small bonus: all parts together deal 110% / 120% / 130% for 1 / 2 / 3
		/// Splits (each part 55% / 30% / 16%). The bonus pays only if every part lands, so it rewards aim, not just a big target.
		/// </summary>
		public const float SplitBonus = 0.1f;

		/// <summary>Parts per Split: doubles with each (1, 2, 4, 8).</summary>
		public static int SplitParts(int split) => 1 << System.Math.Clamp(split, 0, 3);

		/// <summary>Radius cuts damage: -25% each.</summary>
		public const float RadiusDamage = 0.75f;

		/// <summary>Homing: -10% damage each (homing rarely misses).</summary>
		public const float HomingDamage = 0.9f;

		/// <summary>
		/// Split with Homing: each part hits for 25%, since all parts reach the same target instead of missing in a fan.
		/// </summary>
		public const float SplitDamageHoming = 0.25f;

		/// <summary>Damage of each Split part: (1 + 10% per Split) shared among the parts (Split II counts as two: it only saves a slot), or a flat 25% with Homing.</summary>
		public readonly float SplitPenalty => Split <= 0 ? 1f : Homing > 0 || SelfHoming ? SplitDamageHoming
			: (1f + SplitBonus * System.Math.Min(Split, 3)) / SplitParts(Split);


		/// <summary>Multiplier from Amplify: 1 + 50% each.</summary>
		public readonly float PowerMultiplier => 1f + PowerPerAmplify * Power;

		/// <summary>Damage price of Split, Radius and Homing (on a form it covers all its parts; on an effect, that effect).</summary>
		public readonly float SpreadPenalty => SplitPenalty * MathF.Pow(RadiusDamage, Radius - RadiusII) * MathF.Pow(HomingDamage, Homing) * (Economy > 0 ? EconomyDamage : 1f);

		public readonly bool IsEmpty => Power == 0 && Split == 0 && Pierce == 0 && Radius == 0 && Duration == 0 && Bounce == 0
			&& Chain == 0 && Homing == 0 && Speed == 0 && Phase == 0 && RadiusII == 0 
			&& Shatter == 0 && PierceII == 0 && SpeedII == 0 && PowerII == 0 && SplitII == 0 && Ricochet == 0
			&& Precision == 0 && Economy == 0 && ArmorBreak == 0 && ArmorBreakII == 0 && ArmorBreakIII == 0 && ArmorBreakIV == 0 && ArmorBreakV == 0;

		public int Get(AugmentStat stat) => stat switch {
			AugmentStat.Power => Power,
			AugmentStat.Split => Split,
			AugmentStat.Pierce => Pierce,
			AugmentStat.Radius => Radius,
			AugmentStat.Duration => Duration,
			AugmentStat.Bounce => Bounce,
			AugmentStat.Chain => Chain,
			AugmentStat.Homing => Homing,
			AugmentStat.Speed => Speed,
			AugmentStat.Phase => Phase,
			AugmentStat.RadiusII => RadiusII,
			AugmentStat.Shatter => Shatter,
			AugmentStat.PierceII => PierceII,
			AugmentStat.SpeedII => SpeedII,
			AugmentStat.PowerII => PowerII,
			AugmentStat.SplitII => SplitII,
			AugmentStat.Ricochet => Ricochet,
			AugmentStat.Precision => Precision,
			AugmentStat.Economy => Economy,
			AugmentStat.ArmorBreak => ArmorBreak,
			AugmentStat.ArmorBreakII => ArmorBreakII,
			AugmentStat.ArmorBreakIII => ArmorBreakIII,
			AugmentStat.ArmorBreakIV => ArmorBreakIV,
			AugmentStat.ArmorBreakV => ArmorBreakV,
			_ => 0,
		};

		public void Add(AugmentStat stat) {
			switch (stat) {
				case AugmentStat.Power: Power++; break;
				case AugmentStat.Split: Split++; break;
				case AugmentStat.Pierce: Pierce++; break;
				case AugmentStat.Radius: Radius++; break;
				case AugmentStat.Duration: Duration++; break;
				case AugmentStat.Bounce: Bounce++; break;
				case AugmentStat.Chain: Chain++; break;
				case AugmentStat.Homing: Homing++; break;
				case AugmentStat.Speed: Speed++; break;
				case AugmentStat.Phase: Phase++; break;
				case AugmentStat.RadiusII: RadiusII++; Radius += 2; break;
				case AugmentStat.Shatter: Shatter++; break;
				case AugmentStat.PierceII: PierceII++; Pierce += 2; break;
				case AugmentStat.SpeedII: SpeedII++; Speed += 2; break;
				case AugmentStat.PowerII: PowerII++; Power += 2; break;
				case AugmentStat.SplitII: SplitII++; Split += 2; break;
				case AugmentStat.Ricochet: Ricochet++; break;
				case AugmentStat.Precision: Precision++; break;
				case AugmentStat.Economy: Economy++; break;
				case AugmentStat.ArmorBreak: ArmorBreak++; break;
				case AugmentStat.ArmorBreakII: ArmorBreakII++; break;
				case AugmentStat.ArmorBreakIII: ArmorBreakIII++; break;
				case AugmentStat.ArmorBreakIV: ArmorBreakIV++; break;
				case AugmentStat.ArmorBreakV: ArmorBreakV++; break;
			}
		}
	}
}
