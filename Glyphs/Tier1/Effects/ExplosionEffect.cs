using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier1.Effects
{
	/// <summary>
	/// Explosion: magic damage to every creature within 3 tiles (+2 per Radius) of the hit; does not break tiles. 5 x book power, Amplify +50%. Craft: 5 bombs.
	/// </summary>
	public class ExplosionEffect : StrikeEffect
	{
		public override int ManaCost => 4;
		public override SpellTarget Targets => base.Targets | SpellTarget.Tile | SpellTarget.Point;
		public override int PlaceholderIcon => ItemID.Bomb;
		public override Color InkColor => new(255, 150, 50);
		public override InkStyle InkStyle => InkStyle.Fire;

		public const int BaseDamage = 6;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Bomb, 5);

		protected override float Base => BaseDamage;

		/// <summary>Blast radius: the effect's own area, not the family splash.</summary>
		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) => Explode(cast, npc.Center, stats, npc);

		/// <summary>On a player: an explosion around them that also hurts them (self-detonation: Self, Delay x3, Explosion).</summary>
		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			Explode(cast, target.Center, stats, null);
			base.OnPlayer(cast, target, stats);
		}

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) => Explode(cast, tile.ToWorldCoordinates(), stats, null);

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Explode(cast, world, stats, null);

		/// <summary>The direct target is always hit; the rest by the edge, at most once per cast (<see cref="SpellCast.FirstSplash"/>).</summary>
		void Explode(SpellCast cast, Vector2 at, GlyphStats stats, NPC direct) {
			float radius = 16f * (3 + 2 * stats.Radius);
			foreach (var npc in Main.ActiveNPCs) {
				if (!SpellCast.CanTarget(npc) || SpellCast.Reach(npc, at) > radius)
					continue;
				if (npc != direct && !cast.FirstSplash(this, npc))
					continue;
				int dir = npc.Center.X >= at.X ? 1 : -1;
				var by = npc == direct ? cast : cast.Edge();   // edge: 70%
				by.Strike(npc, by.MagicDamage(BaseDamage, stats), 5f, dir, effectStats: stats);
			}
			SoundEngine.PlaySound(SoundID.Item14, at);
			// burst of ink pixels in the spell's material plus ink dust sparks
			Core.Visuals.InkPixels.Burst(at, 90 + (int)(radius * 1.5f), 5f + radius / 10f, cast.Spell.Style, cast.Spell.Ink, life: 40);
			Core.Visuals.InkPixels.Burst(at, 60 + (int)radius, 9f + radius / 8f, cast.Spell.Style, cast.Spell.Ink, -Vector2.UnitY, 2.6f, 34, Core.Visuals.InkPixels.Kind.Spark);
			int count = (int)(radius / 4f);
			for (int i = 0; i < count; i++) {
				Core.Visuals.InkSparks.Spawn(at, Main.rand.NextVector2Circular(radius / 9f, radius / 9f), Color.Lerp(cast.Spell.Ink, Color.White, Main.rand.NextFloat(0.4f)), 1.4f, Core.Visuals.InkSparks.Motion.Float);
			}
		}
	}
}
