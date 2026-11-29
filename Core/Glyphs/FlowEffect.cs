using ArcaneSyntax.Core.Spells;

namespace ArcaneSyntax.Core.Glyphs
{
	/// <summary>
	/// Flow effect: acts on nobody itself but decides when and how often the rest of the chain fires (Delay, Echo).
	/// Augments always look left, so everything that acts to the right is a flow effect. Fits any form target.
	/// </summary>
	public abstract class FlowEffect : EffectGlyph
	{
		public sealed override SpellTarget Targets =>
			SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point | SpellTarget.Self | SpellTarget.Ally;

		/// <summary>
		/// Whether it delays the rest of the chain (Delay). Such an effect speeds up the cast, but only if an effect
		/// follows it (see <see cref="CompiledSpell.DelayMatters"/>).
		/// </summary>
		public virtual bool Postpones => false;

		/// <summary>
		/// Fires on the target. <paramref name="next"/> is the next effect index; <see cref="SpellCast.RunFrom"/> runs the rest.
		/// True: the rest continues now; false: the effect took it over.
		/// </summary>
		public abstract bool Flow(SpellCast cast, SpellHit hit, int next, GlyphStats stats);

		/// <summary>
		/// Telegraphs the delayed part: ink pixels converge on where it will fire, arriving on time (a wave every 10 ticks,
		/// aimed at where the target is now). <paramref name="offset"/> starts later (Echo telegraphs each repeat). Caster-side visuals only.
		/// </summary>
		protected static void Telegraph(SpellCast cast, SpellHit later, int ticks, int offset = 0) {
			if (Terraria.Main.dedServ)
				return;
			var ink = cast.Spell.Ink;
			var style = cast.Spell.Style;
			for (int t = 0; t < ticks - 4; t += 10) {
				int left = ticks - t;
				float k = 1f - left / (float)ticks;   // 0 at the start, 1 at the deadline
				SpellScheduler.After(System.Math.Max(1, offset + t), () => {
					using var look = Net.FxMirror.Record();
					var at = later.Refresh().World;
					Visuals.InkPixels.Gather(at, 70f - 30f * k, (int)(8 + 14 * k), left, style, ink);
				});
			}
		}
	}
}
