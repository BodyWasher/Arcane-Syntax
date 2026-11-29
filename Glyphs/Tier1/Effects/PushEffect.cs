using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Status;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects
{
	/// <summary>Push: knocks a creature away from the player; on self, a dash to the cursor.</summary>
	public class PushEffect : ControlEffect
	{
		public override int ManaCost => 1;

		/// <summary>Force effect: a repeat adds a push (75%, 50%) instead of replacing it.</summary>
		public override int MaxRepeats => GlyphStats.MaxRepeats;
		public override int PlaceholderIcon => ItemID.CobaltShield;
		public override Color InkColor => new(120, 200, 230);
		public override InkStyle InkStyle => InkStyle.Wind;
		public override AugmentStat AcceptedAugments => AugmentStat.Power | AugmentStat.Radius;
		public override bool Harmful => true;   // another player only with PvP, and only yourself: a client does not set another player's velocity

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Gel, 20);

		// shove on sineOut (Glyphs/Common/Shove): path in tiles over ShoveTicks
		const int ShoveTicks = 16;
		static float PathTiles(GlyphStats stats) => 9f + 3f * stats.Power;

		protected override void ControlCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			if (!Common.Slam.Movable(npc))
				return;   // bosses, worms and unmovable creatures
			var dir = (npc.Center - cast.Caster.Center).SafeNormalize(Vector2.UnitX);
			float resist = MathHelper.Lerp(0.5f, 1f, npc.knockBackResist);
			float tiles = PathTiles(stats) * resist * (stats.Repeat > 0 ? stats.GentleRepeatScale : 1f);
			Common.ShovedNPC.Start(npc, (dir + new Vector2(0f, -0.15f)) * tiles * 16f, ShoveTicks, InkColor);
			// one ring at the push point and a Levitation trail behind the creature
			Core.Visuals.Booms.Ring(npc.Center - dir * npc.width * 0.5f, dir, npc.height * 0.6f + 16f, InkColor, 12);
		}

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			var dir = (cast.Aim - target.Center).SafeNormalize(Vector2.UnitX * target.direction);
			float tiles = PathTiles(stats) * (stats.Repeat > 0 ? stats.GentleRepeatScale : 1f);
			if (target.whoAmI == Main.myPlayer)
				target.GetModPlayer<Common.ShovedPlayer>().Start(dir * tiles * 16f, ShoveTicks, InkColor);
			Core.Visuals.Booms.Ring(target.Center, dir, 30f, InkColor, 12);
		}
	}
}
