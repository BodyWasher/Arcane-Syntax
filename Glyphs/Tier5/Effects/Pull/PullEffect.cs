using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Pull
{
	/// <summary>Pull (pair to Push): a creature is pulled to the player; a block or point pulls you there like a hook; Self is a hook to the cursor.
	/// Amplify strengthens the pull, Radius pulls everything around the target; repeats add pulls (75%, 50%). Bosses and no-knockback creatures are not moved.</summary>
	public class PullEffect : ControlEffect
	{
		public override int Tier => 5;
		public override int ManaCost => 2;
		public override int MaxRepeats => GlyphStats.MaxRepeats;
		public override SpellTarget Targets => base.Targets | SpellTarget.Tile | SpellTarget.Point;
		public override int PlaceholderIcon => ItemID.GrapplingHook;
		public override Color InkColor => new(110, 230, 210);
		public override InkStyle InkStyle => InkStyle.Wind;
		public override AugmentStat AcceptedAugments => AugmentStat.Power | AugmentStat.Radius;
		public override bool Harmful => true;   // like Push: "around me" pulls creatures, not you

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.GrapplingHook);
			recipe.AddIngredient(ItemID.FragmentVortex, 5);
		}

		/// <summary>Yank a creature to the player: stronger the farther it is, so a near one does not overshoot.</summary>
		protected override void ControlCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			if (Common.Slam.IsWorm(npc) || npc.knockBackResist <= 0f)
				return;   // worms and no-knockback creatures
			// shift toward the player on sineOut (Glyphs/Common/Shove) to a spot beside them, not beyond the limit
			var toCaster = cast.Caster.Center - npc.Center;
			var dir = toCaster.SafeNormalize(Vector2.UnitX);
			float resist = MathHelper.Lerp(0.5f, 1f, npc.knockBackResist);
			float reach = (cast.Caster.width + npc.width) * 0.5f + 24f;
			float tiles = System.Math.Max(0f, toCaster.Length() - reach) / 16f;
			tiles = System.Math.Min(tiles, (14f + 4f * stats.Power) * resist * (stats.Repeat > 0 ? stats.GentleRepeatScale : 1f));
			Common.ShovedNPC.Start(npc, dir * tiles * 16f, ShoveTicks, InkColor);
			// one ring and the trail from Levitation
			Core.Visuals.Booms.Ring(npc.Center, dir, npc.height * 0.6f + 16f, InkColor, 12);
		}

		const int ShoveTicks = 16;

		/// <summary>Self: toward the cursor like a hook; another player is not moved (a client sets only its own velocity).</summary>
		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI == cast.Caster.whoAmI)
				Hook(cast, cast.Aim, stats);
		}

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) => Hook(cast, tile.ToWorldCoordinates(), stats);

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Hook(cast, world, stats);

		void Hook(SpellCast cast, Vector2 to, GlyphStats stats) {
			var player = cast.Caster;
			// average speed; the sineOut peak is about x1.6
			float speed = (13f + 3f * stats.Power) * (stats.Repeat > 0 ? 1f + 0.5f * stats.GentleRepeatScale : 1f);
			PullPlayer.Start(player, to, speed, InkColor);
			SoundEngine.PlaySound(SoundID.Item64 with { Pitch = 0.3f, Volume = 0.7f }, player.Center);
			var dirTo = (to - player.Center).SafeNormalize(Vector2.UnitX);
			Core.Visuals.Booms.Ring(player.Center, dirTo, 30f, InkColor, 12);
		}

	}
}
