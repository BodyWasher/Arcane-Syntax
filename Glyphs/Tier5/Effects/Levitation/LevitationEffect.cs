using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Levitation
{
	/// <summary>Levitation: a creature rises 12 tiles (+4 per Amplify), hangs 0.5 s (+0.5 s per Extend) and slams down for <see cref="LandingBase"/> x book power.
	/// A repeat during the animation does not restart it; bosses and unmovable creatures are ignored; on self, rise and hover. Visuals: <see cref="LevitatedNPC"/>.</summary>
	public class LevitationEffect : ControlEffect
	{
		public override int Tier => 5;
		public override int ManaCost => 3;
		public override bool Harmful => true;
		public override AugmentStat AcceptedAugments => AugmentStat.Power | AugmentStat.Duration | AugmentStat.Radius;
		public override int PlaceholderIcon => ItemID.GravityGlobe;
		public override Color InkColor => new(185, 140, 255);
		public override InkStyle InkStyle => InkStyle.Arcane;

		public const int LandingBase = 10;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.GravitationPotion, 3);
			recipe.AddIngredient(ItemID.FragmentVortex, 5);
		}

		static float LiftPx(GlyphStats stats) => 16f * (12 + 4 * stats.Power);

		static int HangTicks(GlyphStats stats) => 30 + 30 * stats.Duration;

		protected override void ControlCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			if (!Common.Slam.Movable(npc))
				return;   // bosses, worms, immovable creatures
			LevitatedNPC.Start(npc, cast, cast.MagicDamage(LandingBase, stats), LiftPx(stats), HangTicks(stats));
		}

		/// <summary>Self: rise and hover; another player is not moved (a client sets only its own velocity).</summary>
		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI == cast.Caster.whoAmI && target.whoAmI == Main.myPlayer)
				target.GetModPlayer<LevitatedPlayer>().Start(LiftPx(stats), HangTicks(stats) * 2);
		}
	}
}
