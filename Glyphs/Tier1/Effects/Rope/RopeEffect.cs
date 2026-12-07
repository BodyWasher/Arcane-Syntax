using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Rope
{
	/// <summary>Rope: a rope from where the spell lands down to the ground (at most 40 tiles) for 60 s (+30 s per Extend).</summary>
	public class RopeEffect : EffectGlyph
	{
		public override int ManaCost => 2;
		public override SpellTarget Targets => SpellTarget.Tile | SpellTarget.Point | SpellTarget.Self;
		public override AugmentStat AcceptedAugments => AugmentStat.Duration;
		public override int PlaceholderIcon => ItemID.RopeCoil;
		public override Color InkColor => new(200, 160, 100);
		public override InkStyle InkStyle => InkStyle.Earth;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Rope, 50);

		public const int MaxLength = 40;
		public const int Seconds = 60;
		public const int SecondsPerExtend = 30;
		/// <summary>Ropes of all casts together; the oldest goes first.</summary>
		public const int MaxTiles = 200;

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) => Drop(cast, Placement.CenterBeside(cast, tile, 0), stats);

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Drop(cast, world.ToTileCoordinates(), stats);

		/// <summary>Self: a rope from above the caster's head down to the ground.</summary>
		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI == cast.Caster.whoAmI)
				Drop(cast, (target.Top + new Vector2(0f, -8f)).ToTileCoordinates(), stats);
		}

		void Drop(SpellCast cast, Point from, GlyphStats stats) {
			if (cast.Caster.whoAmI != Main.myPlayer || !cast.FirstTime(this))
				return;
			int ticks = 60 * (Seconds + SecondsPerExtend * stats.Duration);
			int n = 0;
			for (int y = from.Y; y < from.Y + MaxLength; y++) {
				if (!WorldGen.InWorld(from.X, y, 2) || WorldGen.SolidTile(from.X, y))
					break;
				if (!TemporaryTiles.Place(from.X, y, TileID.Rope, ticks, MaxTiles))
					break;
				n++;
			}
			if (n == 0) {
				cast.Fizzle(this, from.ToWorldCoordinates());
				return;
			}
			SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.2f }, from.ToWorldCoordinates());
			for (int i = 0; i < n; i += 2)
				InkSparks.Spawn(new Point(from.X, from.Y + i).ToWorldCoordinates(), new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), 0.4f), InkColor, 0.8f, InkSparks.Motion.Fall);
		}
	}
}
