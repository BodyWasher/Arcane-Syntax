using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects.Starfall
{
	/// <summary>
	/// A star falls from the sky onto the hit point (like Starfury) and hits everything within 1.5 tiles (+2 per Radius).
	/// The star takes ~0.4 s, so a fast target can be missed.
	/// </summary>
	public class StarfallEffect : StrikeEffect
	{
		public override int Tier => 3;
		public override int ManaCost => 5;
		public override int CastWeight => 3;
		public override SpellTarget Targets => base.Targets | SpellTarget.Tile | SpellTarget.Point;
		public override int PlaceholderIcon => ItemID.Starfury;
		public override Color InkColor => new(255, 230, 110);
		public override InkStyle InkStyle => InkStyle.Holy;

		public const int BaseDamage = 12;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.FallenStar, 10);
			recipe.AddIngredient(ItemID.SoulofLight, 3);
		}

		protected override float Base => BaseDamage;

		/// <summary>Starfall radius: the landing area, not the family splash.</summary>
		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) => FallingStar.Drop(cast, this, stats, npc.Center, npc);

		/// <summary>On a player: the star falls on them and damage is immediate (the star itself only hits creatures).</summary>
		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			FallingStar.Drop(cast, this, stats, target.Center, null);
			base.OnPlayer(cast, target, stats);
		}

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) => FallingStar.Drop(cast, this, stats, tile.ToWorldCoordinates(), null);

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => FallingStar.Drop(cast, this, stats, world, null);
	}
}
