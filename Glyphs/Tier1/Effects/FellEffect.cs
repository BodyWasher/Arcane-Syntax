using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Glyphs.Common;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects
{
	/// <summary>
	/// Fell: Touch cuts a whole tree (also cactus, giant mushroom) by hitting the lowest trunk block; the rest falls like with an axe. Flying forms catch the trunk in flight
	/// and cut the hit block: everything above falls, one tree per bolt (more with Pierce). Craft: copper or tin axe.
	/// </summary>
	public class FellEffect : TerrainEffect
	{
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.CopperAxe;
		public override Color InkColor => new(140, 190, 90);
		public override InkStyle InkStyle => InkStyle.Nature;

		public const string AxeGroup = "ArcaneSyntax:CopperOrTinAxe";

		public override void Essence(Recipe recipe) => recipe.AddRecipeGroup(AxeGroup);

		public override void AddRecipeGroups() =>
			RecipeGroup.RegisterGroup(AxeGroup, new RecipeGroup(
				() => Terraria.Localization.Language.GetTextValue("Mods.ArcaneSyntax.GlyphItem.AnyCopperAxe"), ItemID.CopperAxe, ItemID.TinAxe));

		public override bool CatchesTile(Tile tile) => Main.tileAxe[tile.TileType];

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) => Chop(tile.X, tile.Y, fromRoot: !cast.InFlight);

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) {
			var p = world.ToTileCoordinates();
			Chop(p.X, p.Y, fromRoot: !cast.InFlight);
		}

		static void Chop(int x, int y, bool fromRoot) {
			if (!WorldGen.InWorld(x, y, 2))
				return;
			var t = Main.tile[x, y];
			if (!t.HasTile || !Main.tileAxe[t.TileType])
				return;
			int type = t.TileType;
			// down the trunk to the last block of the same type
			if (fromRoot)
				while (WorldGen.InWorld(x, y + 1, 2) && Main.tile[x, y + 1].HasTile && Main.tile[x, y + 1].TileType == type)
					y++;
			WorldGen.KillTile(x, y);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, 0, x, y);
		}
	}
}
