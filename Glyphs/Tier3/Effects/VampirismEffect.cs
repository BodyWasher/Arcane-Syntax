using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using ArcaneSyntax.Core.Status;

namespace ArcaneSyntax.Glyphs.Tier3.Effects
{
	/// <summary>
	/// Marks a creature for 3 s: spell damage on it heals the caster 7.5%, at most 5 HP per hit (+2 per Amplify), from the <see cref="SpellLeech"/> pool.
	/// Place before damage. Counts as a Heal (one per spell), weighs 3 glyphs.
	/// </summary>
	public class VampirismEffect : MarkEffect
	{
		public override int Tier => 3;
		public override int ManaCost => 2;
		public override GlyphSource Source => GlyphSource.Found;
		public override GlyphLoot Loot => new() {
			Npcs = new int[] { NPCID.BigMimicCrimson, NPCID.BigMimicCorruption },
			NpcDropDenominator = 3,
		};
		public override int PlaceholderIcon => ItemID.VampireKnives;
		public override Color InkColor => new(200, 30, 50);
		public override InkStyle InkStyle => InkStyle.Blood;
		public override int CastWeight => 3;
		public override string OncePerSpell => "Heal";

		protected override int BaseTicks => DrainedNPC.MarkTicks;

		protected override void MarkCreature(SpellCast cast, NPC npc, GlyphStats stats) =>
			DrainedNPC.Mark(npc, Ticks(stats), stats.Power);
	}
}
