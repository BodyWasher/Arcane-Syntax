using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneSyntax.Glyphs.Common
{
	/// <summary>
	/// Terrain family: blocks and liquids (Dig I-IV, Fell, Water, Lava, Evaporate, Ice). In Glyphs/Common, not Core, because it uses <see cref="Mining"/> and <see cref="Placement"/>.
	/// Block or point: the glyph handles it. Creature or player: acts where it stands (<see cref="AtEntity"/>); Dig digs underfoot, Ice encases a creature or puts a platform under a player. Radius means area.
	/// </summary>
	public abstract class TerrainEffect : EffectGlyph
	{
		public override SpellTarget Targets =>
			SpellTarget.Tile | SpellTarget.Point | SpellTarget.Creature | SpellTarget.Self | SpellTarget.Ally;

		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) => AtEntity(cast, npc.Hitbox, stats, isPlayer: false);

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) => AtEntity(cast, target.Hitbox, stats, isPlayer: true);

		/// <summary>Act where a creature or player stands (<paramref name="box"/> is its hitbox).</summary>
		protected virtual void AtEntity(SpellCast cast, Rectangle box, GlyphStats stats, bool isPlayer) =>
			OnPoint(cast, box.Center.ToVector2(), stats);

		/// <summary>Block right under the feet (the one stood on).</summary>
		protected static Point UnderFeet(Rectangle box) => new(box.Center.X / 16, (box.Bottom + 2) / 16);
	}
}
