using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Glyphs
{
	/// <summary>
	/// Base glyph; forms, effects and augments derive from it. Glyphs register themselves (ModType autoload)
	/// and are stored in saves and packets by <see cref="ModType.FullName"/>.
	/// </summary>
	public abstract class Glyph : ModType, ILocalizedModType
	{
		public string LocalizationCategory => "Glyphs";

		public virtual LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), PrettyPrintName);
		public virtual LocalizedText Description => this.GetLocalization(nameof(Description), () => "");

		public abstract GlyphKind Kind { get; }

		/// <summary>Glyph tier: it can be placed only in a book of this tier or higher.</summary>
		public virtual int Tier => 1;

		/// <summary>
		/// Book tier from which the glyph can be placed and cast; normally equal to <see cref="Tier"/>.
		/// </summary>
		public virtual int BookTier => Tier;

		/// <summary>Cost in vanilla mana.</summary>
		public abstract int ManaCost { get; }

		/// <summary>Augment stats this glyph accepts.</summary>
		public virtual AugmentStat AcceptedAugments => AugmentStat.None;

		/// <summary>How many augments of one kind may be attached to this glyph.</summary>
		public virtual int MaxAugmentsPerStat => 3;

		/// <summary>How many glyphs this one counts as for cast speed (heavy ones, like Heal, slow the cast more).</summary>
		public virtual int CastWeight => 1;

		/// <summary>The book's free weight does not cover this glyph's weight (Heal).</summary>
		public virtual bool WeightIgnoresBook => false;

		/// <summary>
		/// "Once per spell" key: two glyphs with the same key cannot share a chain (all Heal levels use one key). Null: no limit.
		/// </summary>
		public virtual string OncePerSpell => null;

		/// <summary>The same glyph again in one spell costs twice the mana of the previous copy (potions).</summary>
		public virtual bool RepeatDoublesMana => false;

		/// <summary>How many glyphs with the same <see cref="OncePerSpell"/> key a chain may hold (1 = once).</summary>
		public virtual int MaxPerSpell => 1;

		/// <summary>Extra cast weight of every glyph with this key after the first (potion buffs: +1 each).</summary>
		public virtual int WeightPerExtra => 0;

		/// <summary>
		/// Former class names (without the mod prefix) of a glyph that was renamed or changed kind; saves still hold them
		/// (learned glyphs, spells, glyph items).
		/// </summary>
		public virtual string[] LegacyNames => null;

		/// <summary>Ink colour of the glyph: UI highlight and particle colour.</summary>
		public virtual Color InkColor => Color.White;

		/// <summary>Material look (fire, ice, shadow...): drawing of trails and flashes of this spell colour. See <see cref="Visuals.InkStyle"/>.</summary>
		public virtual Visuals.InkStyle InkStyle => Visuals.InkStyle.Arcane;

		/// <summary>Where the player gets the glyph: known from the start, crafted, or found only.</summary>
		public virtual GlyphSource Source => GlyphSource.Crafted;

		/// <summary>
		/// Essence for the glyph item recipe (only for <see cref="GlyphSource.Crafted"/>): add ingredients to <paramref name="recipe"/>.
		/// The station (Scribe's Desk) and the tier's blank glyph are added by GlyphItem.
		/// </summary>
		public virtual void Essence(Recipe recipe) { }

		/// <summary>Own recipe groups for the essence (e.g. "copper or tin axe"). Called from AddRecipeGroups.</summary>
		public virtual void AddRecipeGroups() { }

		/// <summary>Where the find is located (only for <see cref="GlyphSource.Found"/>); null: lab command only.</summary>
		public virtual GlyphLoot Loot => null;

		/// <summary>Vanilla item whose icon stands in for the glyph icon while there is no art.</summary>
		public virtual int PlaceholderIcon => 0;

		/// <summary>Path to the glyph's own icon; by default the file next to the class (<c>Glyphs/Tier1/Effects/HarmEffect.png</c>).</summary>
		public virtual string IconTexture => (GetType().Namespace + "." + Name).Replace('.', '/');

		protected sealed override void Register() {
			ModTypeLookup<Glyph>.Register(this);
			GlyphRegistry.Add(this);
		}

		public sealed override void SetupContent() {
			SetStaticDefaults();
			_ = DisplayName;
			_ = Description;
		}

		/// <summary>
		/// Whether the glyph accepts an augment. Shared rules: Lightning is accepted by all forms and by effects that hit creatures;
		/// the "II" augments by whoever accepts the plain one. A glyph declares the rest itself. Nothing is forbidden except
		/// what is meaningless.
		/// </summary>
		public bool Accepts(AugmentStat stat) => stat switch {
			AugmentStat.PierceII => (AcceptedAugments & AugmentStat.Pierce) != 0,
			AugmentStat.SpeedII => (AcceptedAugments & AugmentStat.Speed) != 0,
			AugmentStat.Chain => Kind == GlyphKind.Form || this is EffectGlyph { Targets: var t } and not FlowEffect && (t & SpellTarget.Creature) != 0,
			AugmentStat.RadiusII => (AcceptedAugments & AugmentStat.Radius) != 0,
			AugmentStat.PowerII => (AcceptedAugments & AugmentStat.Power) != 0,
			AugmentStat.SplitII => (AcceptedAugments & AugmentStat.Split) != 0,
			// Economy: anything that costs mana; Precision and Armor Break: forms and damage effects
			AugmentStat.Economy => ManaCost > 0,
			AugmentStat.Precision or AugmentStat.ArmorBreak or AugmentStat.ArmorBreakII or AugmentStat.ArmorBreakIII
				or AugmentStat.ArmorBreakIV or AugmentStat.ArmorBreakV => Kind == GlyphKind.Form || this is EffectGlyph { DealsDamage: true },
			_ => (AcceptedAugments & stat) != 0,
		};
	}

	public abstract class AugmentGlyph : Glyph
	{
		public sealed override GlyphKind Kind => GlyphKind.Augment;

		/// <summary>The stat this augment adds to the glyph before it.</summary>
		public abstract AugmentStat Stat { get; }
	}
}
