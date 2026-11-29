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
	/// <summary>Acid Venom (strong damage over time) for 4 s (+2 s per Extend).</summary>
	public class VenomEffect : AfflictionEffect
	{
		public override int Tier => 3;
		public override int ManaCost => 3;
		public override int PlaceholderIcon => ItemID.VenomStaff;
		public override Color InkColor => new(170, 80, 220);
		public override InkStyle InkStyle => InkStyle.Shadow;

		// on a creature: like plain Poison (drips, nature material) but twice as dense
		protected override InkStyle PixelStyle => InkStyle.Nature;
		protected override float PixelDensity => 2f;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.SpiderFang, 3);

		protected override int Buff => BuffID.Venom;
		protected override int BaseSeconds => 4;
		protected override int SecondsPerExtend => 2;

		/// <summary>"Poisoned blood" reaction: on a bleeding target the venom acts twice as fast (same damage, half the duration).</summary>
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
