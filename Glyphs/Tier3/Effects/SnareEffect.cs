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
	/// <summary>Holds a creature in place for 1 s (+1 s per Extend). Does not work on bosses.</summary>
	public class SnareEffect : ControlEffect
	{
		public override int Tier => 3;
		public override int ManaCost => 2;
		public override SpellTarget Targets => base.Targets | SpellTarget.Ally;
		public override bool Harmful => true;
		public override int PlaceholderIcon => ItemID.FrostCore;
		public override Color InkColor => new(170, 200, 230);
		public override InkStyle InkStyle => InkStyle.Frost;
		public override AugmentStat AcceptedAugments => AugmentStat.Duration | AugmentStat.Radius;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.FrostCore);

		/// <summary>On a player: vanilla Webbed for the same time.</summary>
		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) =>
			PlayerBuffs.Give(target, BuffID.Webbed, 60 * (1 + stats.Duration));

		protected override void ControlCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			if (npc.boss)
				return;
			SlowedNPC.Apply(npc, 1f, 60 * (1 + stats.Duration), InkColor);
			// while held, pixels hang motionless around the target, then crumble
			AfflictionLook.Mark(npc, InkStyle, InkColor, 60 * (1 + stats.Duration), AfflictionLook.Motion.Hang);
			for (int i = 0; i < 10; i++) {
				var d = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Iron, 0f, 0f, 0, default, 1.1f);
				d.noGravity = true;
			}
		}
	}
}
