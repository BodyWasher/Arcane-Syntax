using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Status;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects
{
	/// <summary>Launch: on self a jump up; on a creature, throws it up. Craft: 10 clouds.</summary>
	public class LaunchEffect : ControlEffect
	{
		public override int ManaCost => 1;

		/// <summary>Force effect: a repeat launches higher (75%, 50%) instead of replacing the launch.</summary>
		public override int MaxRepeats => GlyphStats.MaxRepeats;
		public override int PlaceholderIcon => ItemID.CloudinaBottle;
		public override Color InkColor => new(200, 230, 255);
		public override InkStyle InkStyle => InkStyle.Wind;
		public override AugmentStat AcceptedAugments => AugmentStat.Power | AugmentStat.Radius;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Cloud, 10);

		// rise on sineOut (Glyphs/Common/Shove), then normal gravity; about 32 px/tick on average, 28 tiles (+6 per Amplify) in 14 ticks
		const int ShoveTicks = 14;
		static float PathTiles(GlyphStats stats) => 28f + 6f * stats.Power;

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			float tiles = PathTiles(stats) * (stats.Repeat > 0 ? stats.GentleRepeatScale : 1f);
			if (target.whoAmI == Main.myPlayer)
				target.GetModPlayer<Common.ShovedPlayer>().Start(new Vector2(0f, -tiles * 16f), ShoveTicks, InkColor);
			Lift(target);
		}

		protected override void ControlCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			// bosses, worms and unmovable creatures do not rise; knockback resistance cuts the launch by at most half
			if (!Common.Slam.Movable(npc))
				return;
			float resist = MathHelper.Lerp(0.5f, 1f, npc.knockBackResist);
			if (npc.aiStyle == NPCAIStyleID.Slime)
				resist *= 0.5f;   // slimes are light and bouncy: a full launch sent them off the screen
			float tiles = PathTiles(stats) * resist * (stats.Repeat > 0 ? stats.GentleRepeatScale : 1f);
			Common.ShovedNPC.Start(npc, new Vector2(0f, -tiles * 16f), ShoveTicks, InkColor);
			Lift(npc);
		}

		/// <summary>
		/// Rising burst (Levitation style): one ring under the feet, a Levitation trail behind the riser, and a puff of ink pixels and sparks spreading sideways and down.
		/// </summary>
		void Lift(Entity who) {
			var feet = who.Bottom;
			Core.Visuals.Booms.Ring(feet, -Vector2.UnitY, who.width * 0.7f + 16f, InkColor, 12);
			Core.Visuals.InkPixels.Burst(feet, 60 + who.width, 6f, InkStyle, InkColor, Vector2.UnitY, 3.4f, 34);
			for (int i = 0; i < 24; i++)
				Core.Visuals.InkSparks.Spawn(feet + new Vector2(Main.rand.NextFloat(-who.width / 2f, who.width / 2f), -2f),
					new Vector2(Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-1.5f, 1f)), Main.rand.NextBool(3) ? Color.White : InkColor,
					Main.rand.NextFloat(1f, 1.5f), Core.Visuals.InkSparks.Motion.Burst);
		}
	}
}
