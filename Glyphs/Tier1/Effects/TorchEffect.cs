using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects
{
	/// <summary>Torch: places a real torch where the spell lands (it stays, unlike Light). At most 10 per cast.</summary>
	public class TorchEffect : EffectGlyph
	{
		public override int ManaCost => 1;
		public override SpellTarget Targets => SpellTarget.Tile | SpellTarget.Point;
		public override int PlaceholderIcon => ItemID.Torch;
		public override Color InkColor => new(255, 190, 90);
		public override InkStyle InkStyle => InkStyle.Fire;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Torch, 99);

		public const int MaxPerCast = 10;

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) => Place(cast, Placement.CenterBeside(cast, tile, 0));

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Place(cast, world.ToTileCoordinates());

		void Place(SpellCast cast, Point at) {
			if (cast.Caster.whoAmI != Main.myPlayer || !WorldGen.InWorld(at.X, at.Y, 2) || Main.tile[at.X, at.Y].HasTile)
				return;
			if (!cast.TakeBudget(this, MaxPerCast))
				return;
			if (!WorldGen.PlaceTile(at.X, at.Y, TileID.Torches, mute: true, style: 0)) {
				cast.Fizzle(this, at.ToWorldCoordinates());
				return;
			}
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendTileSquare(-1, at.X, at.Y);
			SoundEngine.PlaySound(SoundID.Dig with { Pitch = 0.4f, Volume = 0.6f }, at.ToWorldCoordinates());
			InkPixels.Burst(at.ToWorldCoordinates(), 14, 2.5f, InkStyle, InkColor, life: 24);
		}
	}
}
