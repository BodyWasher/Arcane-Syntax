using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Forms
{
	/// <summary>Touch: triggers at the cursor within reach (like a pickaxe). Fast.</summary>
	public class TouchForm : FormGlyph
	{
		public override int ManaCost => 0;
		public override GlyphSource Source => GlyphSource.Starter;
		public override bool CarriesToAllies => true;   // carries buffs to allies
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 12;
		public override int PlaceholderIcon => ItemID.FeralClaws;
		public override Color InkColor => new(90, 140, 210);
		public override AugmentStat AcceptedAugments => AugmentStat.Radius;

		/// <summary>Radius: hits all creatures within 2 tiles of the point per Radius.</summary>
		public const int AreaTilesPerRadius = 2;

		/// <summary>Reach in tiles (plus the player's block reach bonuses).</summary>
		public const int RangeTiles = 10;

		public static bool InRange(Player player, Vector2 world) =>
			Vector2.Distance(player.Center, world) <= (RangeTiles + player.blockRange) * 16f + 8f;

		public override bool CanCast(SpellCast cast) => InRange(cast.Caster, cast.Aim);

		public override void Cast(SpellCast cast) {
			var aim = cast.Aim;
			var stats = cast.Spell.FormStats;
			if (stats.Radius > 0) {
				Area(cast, aim, stats.Radius);
				return;
			}
			if (cast.Spell.HitsAllies) {
				foreach (var p in Main.ActivePlayers) {
					if (p.whoAmI != cast.Caster.whoAmI && !p.dead && cast.Reaches(p) && p.Hitbox.Contains(aim.ToPoint())) {
						cast.HitPlayer(p);
						Sparks(aim, cast);
						return;
					}
				}
			}
			foreach (var npc in Main.ActiveNPCs) {
				if (SpellCast.CanTarget(npc) && npc.Hitbox.Contains(aim.ToPoint())) {
					cast.HitNPC(npc);
					Sparks(aim, cast);
					return;
				}
			}
			var tile = aim.ToTileCoordinates();
			if (WorldGen.InWorld(tile.X, tile.Y) && Main.tile[tile.X, tile.Y].HasTile)
				cast.HitTile(tile);
			else
				cast.HitPoint(aim);
			Sparks(aim, cast);
		}

		/// <summary>Touch with Radius: all creatures in the circle, plus the block or point at the center. Damage -25% per Radius.</summary>
		static void Area(SpellCast cast, Vector2 aim, int radius) {
			cast.DamageScale *= cast.Spell.FormStats.SpreadPenalty;
			cast.DigChance *= cast.Spell.FormStats.SpreadPenalty;
			float r = AreaTilesPerRadius * radius * 16f;
			foreach (var npc in Main.ActiveNPCs)
				if (SpellCast.CanTarget(npc) && SpellCast.Reach(npc, aim) <= r)
					cast.HitNPC(npc);
			var tile = aim.ToTileCoordinates();
			if (WorldGen.InWorld(tile.X, tile.Y) && Main.tile[tile.X, tile.Y].HasTile)
				cast.HitTile(tile);
			else
				cast.HitPoint(aim);
			for (int i = 0; i < 24; i++) {
				Core.Visuals.InkSparks.Spawn(aim + Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 24f) * r, Vector2.Zero, cast.Spell.Ink, 1f, Core.Visuals.InkSparks.Motion.Float, glow: true);
			}
			Sparks(aim, cast);
		}

		/// <summary>
		/// Click feedback like Great Cursor but smaller: ink pixels in all directions, a few pixel sparks rising, and a scatter of cross-shaped sparks.
		/// </summary>
		static void Sparks(Vector2 at, SpellCast cast) {
			var ink = cast.Spell.Ink;
			Core.Visuals.InkPixels.Burst(at, 12, 4f, cast.Spell.Style, ink, life: 26);
			Core.Visuals.InkPixels.Burst(at, 5, 6f, cast.Spell.Style, ink, -Vector2.UnitY, 2.2f, 22, Core.Visuals.InkPixels.Kind.Spark);
			for (int i = 0; i < 6; i++)
				Core.Visuals.InkSparks.Spawn(at, Main.rand.NextVector2Circular(3.5f, 3.5f), Main.rand.NextBool(4) ? Color.White : ink, Main.rand.NextFloat(0.9f, 1.2f),
					Core.Visuals.InkSparks.Motion.Burst);
		}
	}
}
