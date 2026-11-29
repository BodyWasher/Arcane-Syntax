using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>
	/// Delay: a flow effect: everything to its right happens a second later on the same target (if it died, where it was); on self, where you will be then.
	/// Up to 3 in a row (Self, Delay x3, Explosion blows up after 3 s). Speeds up the cast if an effect follows. Craft: 5-second timer.
	/// </summary>
	public class DelayEffect : FlowEffect
	{
		public override int Tier => 2;
		public override int ManaCost => 0;
		public override int MaxRepeats => GlyphStats.MaxRepeats;
		public override int PlaceholderIcon => ItemID.Timer5Second;
		public override Color InkColor => new(200, 200, 200);
		public override string[] LegacyNames => new[] { "DelayAugment" };
		public override bool Postpones => true;

		/// <summary>Ticks to wait.</summary>
		public virtual int Ticks => 60;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Timer5Second);

		public override bool Flow(SpellCast cast, SpellHit hit, int next, GlyphStats stats) {
			var later = hit.Freeze();
			Telegraph(cast, later, Ticks);
			SpellScheduler.After(Ticks, () => cast.RunFrom(next, later.Refresh()));
			return false;
		}
	}
}
