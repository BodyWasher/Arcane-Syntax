using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Status;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Featherfall
{
	/// <summary>
	/// Featherfall: slow fall. On self the Featherfall buff for 30 s; on a creature it falls slowly for 10 s (<see cref="FeatherfallNPC"/>). Find only (surface chests).
	/// </summary>
	public class FeatherfallEffect : ControlEffect
	{
		public override bool Shared => true;   // applies to the caster and to allies nearby
		public override int ManaCost => 2;
		public override GlyphSource Source => GlyphSource.Found;
		public override GlyphLoot Loot => new() { ChestStyle = 0, Depth = LootDepth.Surface, ChestChance = 0.2f };
		public override SpellTarget Targets => base.Targets | SpellTarget.Ally;   // a feather for a friend is always fine
		public override int PlaceholderIcon => ItemID.FeatherfallPotion;   // icon is the vanilla potion, like potion glyphs
		public override bool IsPotion => true;   // a vanilla potion icon: listed with the potions
		public override Color InkColor => new(245, 245, 230);
		public override InkStyle InkStyle => InkStyle.Wind;
		public override AugmentStat AcceptedAugments => AugmentStat.Duration | AugmentStat.Radius;

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) =>
			PlayerBuffs.Give(target, BuffID.Featherfall, 60 * (30 + 30 * stats.Duration));

		protected override void ControlCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			if (npc.boss)
				return;
			FeatherfallNPC.Start(npc, 60 * (10 + 10 * stats.Duration));
			for (int i = 0; i < 8; i++) {
				var d = Dust.NewDustPerfect(npc.Center, DustID.Cloud, Main.rand.NextVector2Circular(2f, 2f), 100, default, 1f);
				d.noGravity = true;
			}
		}
	}
}
