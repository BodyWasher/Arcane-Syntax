using ArcaneSyntax.Core.Spells;

namespace ArcaneSyntax.Core.Glyphs
{
	/// <summary>Form: decides where the spell lands. Always first and only one in a chain.</summary>
	public abstract class FormGlyph : Glyph
	{
		public sealed override GlyphKind Kind => GlyphKind.Form;

		/// <summary>Where a spell with this form can land.</summary>
		public abstract SpellTarget Produces { get; }

		/// <summary>
		/// A single-target form may hit another player and carry a buff to them (a bolt at a friend).
		/// Multi-bolt forms (Spores, Shards) do not.
		/// </summary>
		public virtual bool CarriesToAllies => false;

		/// <summary>
		/// Targets given the form's augments (Self + Radius also reaches creatures around). An ally is a target only without
		/// Split and Radius: buffs are handed out one at a time, not in a volley or an area.
		/// </summary>
		public virtual SpellTarget ProducesWith(GlyphStats stats) =>
			CarriesToAllies && stats.Split == 0 && stats.Radius == 0 ? Produces | SpellTarget.Ally : Produces;

		/// <summary>The form casts on the player (Self); with Radius this means "around me".</summary>
		public virtual bool CentersOnCaster => false;

		/// <summary>
		/// The form steers itself (Nebula, Spirit). Split parts then hit for 25% like with Homing: they all arrive at one target.
		/// </summary>
		public virtual bool HomesBySelf => false;

		/// <summary>Book use time with this form (ticks).</summary>
		public virtual int UseTime => 20;

		/// <summary>Use time with the form's augments (a slower swing means fewer swings).</summary>
		public virtual int UseTimeWith(GlyphStats stats) => UseTime;

		/// <summary>Chain weight does not slow the cast (Orbital Strike: constant pulse rhythm, the price is mana).</summary>
		public virtual bool IgnoresWeight => false;

		/// <summary>Casts only on a click: holding does not repeat (Great Cursor: damage depends on click rate).</summary>
		public virtual bool ClickOnly => false;

		/// <summary>
		/// A scroll with this form fires a burst of this many ticks per scroll (0: a single cast). For held forms,
		/// where one flame or one needle fan is not a spell.
		/// </summary>
		public virtual int ScrollBurst => 0;

		/// <summary>Whether the spell can be cast right now (e.g. a target in reach). If not, no mana is spent.</summary>
		public virtual bool CanCast(SpellCast cast) => true;

		/// <summary>
		/// This cast costs nothing (the book takes no mana if the normal cast is affordable): Orbital Strike is free
		/// while the column is only aiming and not yet hitting.
		/// </summary>
		public virtual bool CastIsFree(Terraria.Player caster) => false;

		/// <summary>
		/// The effect does nothing in this form's chain (grey in the editor): Orbital Strike does not run utilities
		/// (terrain, teleports, piggy bank...) every 10 ticks.
		/// </summary>
		public virtual bool Ignores(EffectGlyph effect) => false;

		/// <summary>Fires the spell. Called on the casting client only.</summary>
		public abstract void Cast(SpellCast cast);

		/// <summary>Starts a cast. Delay and Echo are flow effects (<see cref="FlowEffect"/>); the form does not know them.</summary>
		public void Launch(SpellCast cast) => Cast(cast);
	}
}
