using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Status;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>Poison: the Poisoned debuff for 8 s (+4 s per Extend). Craft: 5 stingers.</summary>
	public class PoisonEffect : AfflictionEffect
	{
		public override int Tier => 2;
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.Stinger;
		public override Color InkColor => new(110, 200, 60);
		public override InkStyle InkStyle => InkStyle.Nature;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Stinger, 5);

		protected override int Buff => BuffID.Poisoned;
		protected override int BaseSeconds => 8;
		protected override int SecondsPerExtend => 4;

		/// <summary>Poisoned Blood reaction: poison on a bleeding target works twice as fast (same damage, half as long).</summary>
		protected override void AfflictCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			if (!BleedingNPC.IsBleeding(npc)) {
				base.AfflictCreature(cast, npc, stats);
				return;
			}
			int tempo = Tempo(stats) * Reactions.ToxicTempo;
			AfflictionNPC.Apply(npc, BuffFor(stats), System.Math.Max(30, Ticks(stats) / Reactions.ToxicTempo), PowerFor(cast, stats), tempo);
			Reactions.Show(npc, "ToxicBlood", new Color(150, 200, 60), SoundID.NPCHit13);
		}
	}
}
