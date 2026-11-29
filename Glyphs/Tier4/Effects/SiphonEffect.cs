using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using ArcaneSyntax.Core.Status;

namespace ArcaneSyntax.Glyphs.Tier4.Effects
{
	/// <summary>
	/// Marks a creature for 3 s: spell damage on it heals the most wounded nearby player 10%, at most 7 HP per hit (+2 per Amplify), from the caster's spell leech pool (like Spectre armor).
	/// Place before damage. Counts as a Heal (one per spell), weighs 3.
	/// </summary>
	public class SiphonEffect : MarkEffect
	{
		public override int Tier => 4;
		public override int ManaCost => 3;
		public override int PlaceholderIcon => ItemID.SpectreBar;
		public override Color InkColor => new(150, 220, 255);
		public override InkStyle InkStyle => InkStyle.Frost;
		public override int CastWeight => 3;
		public override string OncePerSpell => "Heal";

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.SpectreBar, 10);

		protected override int BaseTicks => SiphonNPC.MarkTicks;

		protected override void MarkCreature(SpellCast cast, NPC npc, GlyphStats stats) =>
			SiphonNPC.Mark(npc, Ticks(stats), stats.Power);
	}
}
