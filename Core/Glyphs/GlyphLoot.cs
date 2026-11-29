namespace ArcaneSyntax.Core.Glyphs
{
	/// <summary>Where to look for a chest holding a found glyph.</summary>
	public enum LootDepth { Any, Surface, Underground }

	/// <summary>
	/// Where a found glyph (<see cref="GlyphSource.Found"/>) comes from. Chests are filled at world generation: chest style
	/// (<c>TileID.Containers</c>, frame X / 36: 0 wooden, 1 gold, 2 locked gold, 10 ivy...), depth and chance.
	/// Creatures drop it with chance 1 in <see cref="NpcDropDenominator"/>.
	/// </summary>
	public sealed record GlyphLoot
	{
		public int ChestStyle { get; init; } = -1;
		public LootDepth Depth { get; init; } = LootDepth.Any;
		public float ChestChance { get; init; }

		public int[] Npcs { get; init; } = System.Array.Empty<int>();
		public int NpcDropDenominator { get; init; } = 25;
	}
}
