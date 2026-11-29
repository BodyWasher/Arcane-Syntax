using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Supernova
{
	/// <summary>Supernova (Explosion II): a star collapses at the hit point (about 0.23 s, follows a direct target) and bursts for <see cref="BaseDamage"/> x book power to everyone within 6 tiles (+2 per Radius), each once per cast.
	/// Strong knockback; held targets take a Shatter hit; blocks are not broken; weight 2, shares the damage ladder. Visuals: <see cref="SupernovaBlast"/>.</summary>
	public class SupernovaEffect : StrikeEffect
	{
		public override int Tier => 5;
		public override int ManaCost => 6;
		public override int CastWeight => 2;
		public override SpellTarget Targets => base.Targets | SpellTarget.Tile | SpellTarget.Point;
		public override int PlaceholderIcon => ItemID.FragmentSolar;
		public override Color InkColor => new(150, 190, 255);
		public override InkStyle InkStyle => InkStyle.Holy;

		public const int BaseDamage = 12;
		public const float RadiusTiles = 6f;
		public const float TilesPerRadius = 2f;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.FragmentSolar, 10);
			recipe.AddIngredient(ItemID.Dynamite, 5);
		}

		protected override float Base => BaseDamage;
		protected override float Knockback => 8f;

		public static float RadiusFor(GlyphStats stats) => 16f * (RadiusTiles + TilesPerRadius * stats.Radius);

		/// <summary>Radius is the blast area, not the family splash.</summary>
		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) => SupernovaBlast.Spawn(cast, this, stats, npc.Center, npc);

		/// <summary>On a player: a blast around them that also hurts them, like Explosion.</summary>
		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			SupernovaBlast.Spawn(cast, this, stats, target.Center, null);
			base.OnPlayer(cast, target, stats);
		}

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) => SupernovaBlast.Spawn(cast, this, stats, tile.ToWorldCoordinates(), null);

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => SupernovaBlast.Spawn(cast, this, stats, world, null);

		/// <summary>Blast hit on one creature (called by the projectile at the flash): a family hit with Shatter.</summary>
		internal void BlastHit(SpellCast cast, NPC npc, GlyphStats stats) => StrikeCreature(cast, npc, stats);
	}
}
