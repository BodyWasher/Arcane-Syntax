using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneSyntax.Core.Spells
{
	public enum SpellHitKind { Creature, Tile, Point, Player }

	/// <summary>
	/// Where the spell landed: a creature, tile, point or player. Lets Delay postpone the rest of the chain onto the same target:
	/// <see cref="Freeze"/> remembers the spot, <see cref="Refresh"/> checks the target is still alive.
	/// </summary>
	public readonly struct SpellHit
	{
		public SpellHitKind Kind { get; }
		public NPC Npc { get; }
		public Player Player { get; }
		public Point Tile { get; }
		public Vector2 World { get; }

		// For a delayed hit on a creature: whose spot it was (the creature may die and the slot be reused).
		readonly int npcType;

		SpellHit(SpellHitKind kind, NPC npc = null, Player player = null, Point tile = default, Vector2 world = default) {
			Kind = kind;
			Npc = npc;
			Player = player;
			Tile = tile;
			World = world;
			npcType = npc?.type ?? 0;
		}

		public static SpellHit At(NPC npc) => new(SpellHitKind.Creature, npc: npc, world: npc.Center);
		public static SpellHit At(Point tile) => new(SpellHitKind.Tile, tile: tile, world: tile.ToWorldCoordinates());
		public static SpellHit At(Vector2 world) => new(SpellHitKind.Point, world: world);
		public static SpellHit At(Player player) => new(SpellHitKind.Player, player: player, world: player.Center);

		/// <summary>
		/// Applies an effect to the target. False: the target is gone, do not run the rest of the chain. A target outside
		/// <see cref="EffectGlyph.Targets"/> fizzles. Harmful on a player: "around me" skips the caster (<see cref="SpellCast.AroundMe"/>),
		/// an ally only with PvP (<see cref="SpellCast.CanHarm"/>).
		/// </summary>
		public bool Apply(SpellCast cast, EffectEntry e) {
			using var look = Net.FxMirror.Record();   // other players see what the effect draws here
			var g = e.Glyph;
			switch (Kind) {
				case SpellHitKind.Creature:
					if (!Npc.active) {
						// killed earlier in this chain (Harm before Explosion): damage that also works on a point still goes
						// off where it stood; everything else is skipped (Pull would yank the caster to the corpse)
						if (g.DealsDamage && (g.Targets & SpellTarget.Point) != 0)
							g.OnPoint(cast, Npc.Center, e.Stats);
						return true;
					}
					if ((g.Targets & SpellTarget.Creature) == 0)
						cast.Fizzle(g, Npc.Center);
					else
						g.OnNPC(cast, Npc, e.Stats);
					break;
				case SpellHitKind.Tile:
					if ((g.Targets & SpellTarget.Tile) == 0)
						cast.Fizzle(g, World);
					else
						g.OnTile(cast, Tile, e.Stats);
					break;
				case SpellHitKind.Point:
					if ((g.Targets & SpellTarget.Point) == 0)
						cast.Fizzle(g, World);
					else
						g.OnPoint(cast, World, e.Stats);
					break;
				case SpellHitKind.Player:
					if (!Player.active || Player.dead)
						return false;
					bool self = Player.whoAmI == cast.Caster.whoAmI;
					if (cast.AroundMe && !g.Shared && (self || !g.Harmful))
						break;   // "around me": players get only shareable boons; harm to a friend is handled below, with PvP
					if ((g.Targets & (self ? SpellTarget.Self : SpellTarget.Ally)) == 0) {
						if (self)
							cast.Fizzle(g, Player.Center);
						break;
					}
					if (g.Harmful && !cast.CanHarm(Player))
						break;   // ally without PvP
					g.OnPlayer(cast, Player, e.Stats);
					break;
			}
			return true;
		}

		/// <summary>Remembers the spot for a delayed hit (a creature: its current centre).</summary>
		public SpellHit Freeze() => Kind == SpellHitKind.Creature
			? new SpellHit(SpellHitKind.Creature, npc: Npc, world: Npc.Center)
			: this;

		/// <summary>
		/// At the moment of the delayed hit: if the creature died or its slot was taken by another, strikes the point where it was
		/// (point effects such as Explosion still fire).
		/// </summary>
		public SpellHit Refresh() {
			if (Kind == SpellHitKind.Creature)
				return !Npc.active || Npc.type != npcType ? At(World) : At(Npc);
			if (Kind == SpellHitKind.Player && Player.active && !Player.dead)
				return At(Player);
			return this;
		}
	}
}
