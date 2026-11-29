using ArcaneSyntax.Core.Visuals;
using Terraria.Audio;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Status;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>
	/// Chill: slows a creature 40% (60% with Amplify) for 4 s (+2 s per Extend). No damage; cold damage is Frost Ignite's. Craft: 10 ice blocks + shiverthorn.
	/// </summary>
	public class ChillEffect : ControlEffect
	{
		public override int Tier => 2;
		public override int ManaCost => 1;
		public override SpellTarget Targets => base.Targets | SpellTarget.Ally;
		public override bool Harmful => true;
		public override int PlaceholderIcon => ItemID.IceBlock;
		public override Color InkColor => new(150, 220, 255);
		public override InkStyle InkStyle => InkStyle.Frost;
		public override AugmentStat AcceptedAugments => AugmentStat.Power | AugmentStat.Duration | AugmentStat.Radius | AugmentStat.Speed;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.IceBlock, 10);
			recipe.AddIngredient(ItemID.Shiverthorn);
		}

		/// <summary>Slow: 40% (60% with Amplify); Accelerate x1.5 each (up to 90%) but half as long.</summary>
		static float Slow(GlyphStats stats) => System.Math.Min(0.9f, (stats.Power > 0 ? 0.6f : 0.4f) * System.MathF.Pow(1.5f, stats.Speed));

		static int Ticks(GlyphStats stats) => System.Math.Max(30, 60 * (4 + 2 * stats.Duration) / Tempo(stats));

		/// <summary>On a player: vanilla Chilled, plus Slow with Amplify.</summary>
		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			PlayerBuffs.Give(target, BuffID.Chilled, Ticks(stats));
			if (stats.Power > 0)
				PlayerBuffs.Give(target, BuffID.Slow, Ticks(stats));
		}

		protected override void ControlCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			if (Reactions.IsWet(npc)) {
				// Freeze reaction: a wet creature freezes solid (a boss is slowed by half)
				Reactions.Dry(npc);
				SlowedNPC.Apply(npc, 1f, Reactions.FreezeTicks, new Color(170, 230, 255));
				Reactions.Show(npc, "Freeze", new Color(170, 230, 255), SoundID.Item30);
				return;
			}
			SlowedNPC.Apply(npc, Slow(stats), Ticks(stats), InkColor);
			// while slowed it sheds ice flakes
			AfflictionLook.Mark(npc, InkStyle, InkColor, Ticks(stats), AfflictionLook.Motion.Crumble);
			for (int i = 0; i < 8; i++) {
				var d = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Frost, 0f, 0f, 100, default, 1.1f);
				d.noGravity = true;
			}
		}
	}
}
