using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneSyntax.Glyphs.Common
{
	/// <summary>
	/// Base for Dig I-IV (terrain family); a glyph only sets the pick power (<see cref="Pick"/>). Block: dig it; creature or player: the block underfoot;
	/// point: nothing. Radius makes a square; Amplify adds a pickaxe hit per block in area digging (pick power never grows).
	/// </summary>
	public abstract class PickaxeEffect : TerrainEffect
	{
		public override SpellTarget Targets => SpellTarget.Tile | SpellTarget.Creature | SpellTarget.Self | SpellTarget.Ally;
		public override AugmentStat AcceptedAugments => AugmentStat.Radius | AugmentStat.Power;

		/// <summary>Pickaxe power (as in vanilla).</summary>
		protected abstract int Pick { get; }

		public override bool Digs => true;

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) {
			if (cast.DigShape != null)
				Mining.DigShape(cast, tile.X, tile.Y, cast.DigShape, cast.DigShapeChance, stats.Radius, Pick, 1 + stats.Power);
			else
				Mining.Dig(cast, tile.X, tile.Y, stats.Radius, Pick, 1 + stats.Power);
		}

		/// <summary>
		/// One block of an area a form swept (Ring, Slash): area-digging hits on that block only. The effect Radius does not add its
		/// own square around every swept block (that gave each block dozens of hits per cast); it only makes the hits rarer.
		/// </summary>
		public void SweepHit(SpellCast cast, Point tile, GlyphStats stats) {
			float chance = Mining.AreaHitChance(cast, stats.Radius);
			for (int h = 0; h < 1 + stats.Power; h++) {
				if (Main.rand.NextFloat() >= chance)
					continue;
				if (Mining.Hit(cast.Caster, tile.X, tile.Y, Pick, false))
					break;
			}
		}

		protected override void AtEntity(SpellCast cast, Rectangle box, GlyphStats stats, bool isPlayer) {
			var feet = UnderFeet(box);
			Mining.Dig(cast, feet.X, feet.Y, stats.Radius, Pick, 1 + stats.Power);
		}
	}
}
