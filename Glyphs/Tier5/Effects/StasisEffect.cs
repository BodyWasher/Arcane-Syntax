using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Status;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Effects
{
	/// <summary>Stasis: a creature freezes for 2 s (+1 s per Extend); a boss is slowed 25% instead (the <see cref="SlowedNPC"/> rule halves it again).
	/// Frozen counts as held, like Snare: a strike on it is a Shatter (+50%) and ends the stasis. Players get vanilla Frozen (others only in PvP).</summary>
	public class StasisEffect : ControlEffect
	{
		public override int Tier => 5;
		public override int ManaCost => 3;
		public override SpellTarget Targets => base.Targets | SpellTarget.Ally;
		public override bool Harmful => true;
		public override int PlaceholderIcon => ItemID.Stopwatch;
		public override Color InkColor => new(200, 180, 255);
		public override InkStyle InkStyle => InkStyle.Arcane;
		public override AugmentStat AcceptedAugments => AugmentStat.Duration | AugmentStat.Radius;

		public const int BaseTicks = 120;
		public const int TicksPerExtend = 60;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.Stopwatch);
			recipe.AddIngredient(ItemID.FragmentNebula, 5);
		}

		static int Ticks(GlyphStats stats) => BaseTicks + TicksPerExtend * stats.Duration;

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) =>
			PlayerBuffs.Give(target, BuffID.Frozen, Ticks(stats));

		protected override void ControlCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			SlowedNPC.Apply(npc, npc.boss ? 0.5f : 1f, Ticks(stats), InkColor);   // bosses: the shared rule x0.5 gives 25%
			// while held, pixels hang motionless around it, then crumble
			AfflictionLook.Mark(npc, InkStyle, InkColor, Ticks(stats), AfflictionLook.Motion.Hang);
			SoundEngine.PlaySound(SoundID.Item28 with { Pitch = -0.4f, Volume = 0.6f, MaxInstances = 3 }, npc.Center);
			// ring of frozen sparks around the creature: they hang in place and fade
			float r = MathHelper.Max(npc.width, npc.height) * 0.6f + 10f;
			for (int i = 0; i < 18; i++) {
				var at = npc.Center + (MathHelper.TwoPi * i / 18f).ToRotationVector2() * r;
				Core.Visuals.InkSparks.Spawn(at, Vector2.Zero, InkColor, 1.2f, Core.Visuals.InkSparks.Motion.Float);
			}
		}
	}
}
