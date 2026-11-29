using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Status;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects
{
	/// <summary>
	/// Marks a creature for 2 s; if it dies in that time it drops its loot again with 25% chance (+25% per Amplify).
	/// Place before damage. Not on bosses.
	/// </summary>
	public class GreedEffect : MarkEffect
	{
		public override int Tier => 3;
		public override int ManaCost => 2;
		public override int PlaceholderIcon => ItemID.GoldCoin;
		public override Color InkColor => new(255, 215, 80);
		public override InkStyle InkStyle => InkStyle.Holy;
		public override string[] LegacyNames => new[] { "GreedAugment" };
		public override GlyphSource Source => GlyphSource.Found;
		public override GlyphLoot Loot => new() {
			Npcs = new int[] { NPCID.Mimic, NPCID.IceMimic, NPCID.BigMimicCorruption, NPCID.BigMimicCrimson, NPCID.BigMimicHallow },
			NpcDropDenominator = 5,
		};

		protected override int BaseTicks => GreedyNPC.MarkTicks;

		protected override void MarkCreature(SpellCast cast, NPC npc, GlyphStats stats) =>
			GreedyNPC.Mark(npc, 1 + stats.Power, Ticks(stats));
	}
}
