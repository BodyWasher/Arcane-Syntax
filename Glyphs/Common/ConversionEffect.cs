using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Common
{
	/// <summary>
	/// Base for biome glyphs (Corruption, Crimson, Hallow, Purification, Mushroom): converts blocks and walls where the spell
	/// lands like a Clentaminator solution (vanilla <see cref="WorldGen.Convert(int, int, int, int)"/>), 2 tiles +2 per Radius.
	/// Self: around the caster. Afterwards the world spreads it by its own rules. Nothing on creatures.
	/// </summary>
	public abstract class ConversionEffect : EffectGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 2;
		public override SpellTarget Targets => SpellTarget.Tile | SpellTarget.Point | SpellTarget.Self;

		public override bool ShapesTerrain => true;
		public override AugmentStat AcceptedAugments => AugmentStat.Radius;

		/// <summary>Target biome (BiomeConversionID).</summary>
		protected abstract int Conversion { get; }

		/// <summary>The matching Clentaminator solution: essence and icon.</summary>
		protected abstract int Solution { get; }

		public override int PlaceholderIcon => Solution;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(Solution, 20);

		/// <summary>Before the vanilla conversion: a biome whose solution needs special ground can make it here.</summary>
		protected virtual void Prepare(Point at, int size) { }

		public const int BaseSize = 2;
		public const int SizePerRadius = 2;

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) => Convert(cast, tile, stats);

		/// <summary>Self: around the caster; the Radius of Self widens it too (+2 per Radius, like the effect's own).</summary>
		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI == cast.Caster.whoAmI)
				Convert(cast, target.Center.ToTileCoordinates(), stats, cast.Spell.FormStats.Radius);
		}

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Convert(cast, world.ToTileCoordinates(), stats);

		void Convert(SpellCast cast, Point at, GlyphStats stats, int extraRadius = 0) {
			if (cast.Caster.whoAmI != Main.myPlayer)
				return;
			int size = BaseSize + SizePerRadius * (stats.Radius + extraRadius);
			Prepare(at, size);
			WorldGen.Convert(at.X, at.Y, Conversion, size);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendTileSquare(-1, at.X - size, at.Y - size, 2 * size + 1, 2 * size + 1);
			if (cast.FirstTime(("conversion", this)))
				SoundEngine.PlaySound(SoundID.Item34 with { Volume = 0.4f, Pitch = 0.3f }, at.ToWorldCoordinates());
			InkPixels.Burst(at.ToWorldCoordinates(), 20 + 8 * size, 3f, InkStyle, InkColor, life: 26);
		}
	}
}
