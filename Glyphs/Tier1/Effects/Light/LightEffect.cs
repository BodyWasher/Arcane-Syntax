using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Light
{
	/// <summary>Light: a wisp at the hit point; on self, a wisp that follows the player.</summary>
	public class LightEffect : EffectGlyph
	{
		public override EffectCategory Category => EffectCategory.World;
		public override bool Shared => true;   // applies to the caster and to allies nearby
		public override int ManaCost => 1;
		public override GlyphSource Source => GlyphSource.Starter;
		public override SpellTarget Targets => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point | SpellTarget.Self;
		public override int PlaceholderIcon => ItemID.Torch;
		public override Color InkColor => new(250, 220, 110);
		public override InkStyle InkStyle => InkStyle.Holy;
		public override AugmentStat AcceptedAugments => AugmentStat.Power | AugmentStat.Duration;

		static int Seconds(GlyphStats s) => 40 + 30 * s.Duration;

		// no orb limit: only the vanilla projectile cap applies
		static void Spawn(SpellCast cast, Vector2 at, bool follow, GlyphStats s) {
			int id = Terraria.Projectile.NewProjectile(cast.Source, at, Vector2.Zero, ModContent.ProjectileType<LightOrb>(), 0, 0f,
				cast.Caster.whoAmI, follow ? 1f : 0f, 1f + 0.5f * s.Power);
			Main.projectile[id].timeLeft = 60 * Seconds(s);
		}

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) {
			// put the wisp in front of the block, not inside it: step back toward the player
			var center = tile.ToWorldCoordinates();
			var back = (cast.Caster.Center - center).SafeNormalize(Vector2.Zero) * 14f;
			Spawn(cast, center + back, false, stats);
		}

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Spawn(cast, world, false, stats);

		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) => Spawn(cast, npc.Center, false, stats);

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) => Spawn(cast, target.Center, true, stats);
	}
}
