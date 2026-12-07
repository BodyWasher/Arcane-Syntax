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
	/// <summary>
	/// Honey (find: jungle ivy chests): on self the Honey buff (regeneration) for 30 s; on a creature sticky honey, a 30% slow for 5 s. Extend lengthens both.
	/// </summary>
	public class HoneyEffect : ControlEffect
	{
		public override int Tier => 2;
		public override bool Shared => true;   // applies to the caster and to allies nearby
		public override int ManaCost => 2;
		public override GlyphSource Source => GlyphSource.Found;
		public override GlyphLoot Loot => new() { ChestStyle = 10, ChestChance = 0.3f };
		public override SpellTarget Targets => base.Targets | SpellTarget.Ally;   // honey for a friend is always fine (beneficial)
		public override int PlaceholderIcon => ItemID.BottledHoney;   // icon is the vanilla honey jar
		public override bool IsPotion => true;   // a vanilla potion icon: listed with the potions
		public override Color InkColor => new(255, 190, 40);
		public override InkStyle InkStyle => InkStyle.Nature;
		public override AugmentStat AcceptedAugments => AugmentStat.Duration | AugmentStat.Radius | AugmentStat.Speed;

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) =>
			PlayerBuffs.Give(target, BuffID.Honey, 60 * (30 + 30 * stats.Duration));

		/// <summary>Stickiness: 30%; Accelerate x1.5 each (up to 90%) but half as long.</summary>
		protected override void ControlCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			SlowedNPC.Apply(npc, System.Math.Min(0.9f, 0.3f * System.MathF.Pow(1.5f, stats.Speed)),
				System.Math.Max(30, 60 * (5 + 3 * stats.Duration) / Tempo(stats)), InkColor);
			for (int i = 0; i < 6; i++)
				Dust.NewDust(npc.position, npc.width, npc.height, DustID.Honey, 0f, 0f, 100, default, 1.1f);
		}
	}
}
