using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Gather
{
	/// <summary>
	/// Gather: for 1.5 s every item within 25 tiles (+10 per Radius) of where the spell lands flies to the caster, like a
	/// huge item magnet. Vanilla does the pulling (<see cref="GatherItem"/>), so it works the same online.
	/// </summary>
	public class GatherEffect : EffectGlyph
	{
		public override int ManaCost => 1;
		public override SpellTarget Targets => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point | SpellTarget.Self;
		public override AugmentStat AcceptedAugments => AugmentStat.Radius | AugmentStat.Duration;
		public override int PlaceholderIcon => ItemID.TreasureMagnet;
		public override Color InkColor => new(250, 220, 110);
		public override InkStyle InkStyle => InkStyle.Wind;

		public override void Essence(Recipe recipe) => recipe.AddRecipeGroup(RecipeGroupID.IronBar, 5).AddIngredient(ItemID.Lens, 2);

		public const float BaseTiles = 25f;
		public const float TilesPerRadius = 10f;
		public const int Ticks = 90;
		public const int TicksPerExtend = 60;

		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) => Pull(cast, npc.Center, stats);

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) => Pull(cast, tile.ToWorldCoordinates(), stats);

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Pull(cast, world, stats);

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) => Pull(cast, target.Center, stats);

		void Pull(SpellCast cast, Vector2 at, GlyphStats stats) {
			if (cast.Caster.whoAmI != Main.myPlayer || !cast.FirstTime(this))
				return;
			float range = 16f * (BaseTiles + TilesPerRadius * stats.Radius);
			cast.Caster.GetModPlayer<GatherPlayer>().Start(at, range, Ticks + TicksPerExtend * stats.Duration);
			SoundEngine.PlaySound(SoundID.Item8 with { Pitch = 0.5f, Volume = 0.6f }, at);
			for (int i = 0; i < 24; i++) {
				var dir = (MathHelper.TwoPi * i / 24f).ToRotationVector2();
				InkSparks.Spawn(at + dir * range * 0.6f, -dir * 3f, InkColor, 0.9f, InkSparks.Motion.Float, glow: true);
			}
		}
	}

	/// <summary>The caster's active Gather: a center and range, for a few ticks.</summary>
	public class GatherPlayer : ModPlayer
	{
		public Vector2 Center;
		public float Range;
		public int TicksLeft;

		public void Start(Vector2 center, float range, int ticks) {
			Center = center;
			Range = range;
			TicksLeft = ticks;
		}

		public override void PostUpdate() {
			if (TicksLeft > 0)
				TicksLeft--;
		}
	}

	/// <summary>Items inside an active Gather are in the caster's grab range wherever the caster stands.</summary>
	public class GatherItem : GlobalItem
	{
		public override void GrabRange(Item item, Player player, ref int grabRange) {
			var g = player.GetModPlayer<GatherPlayer>();
			if (g.TicksLeft > 0 && Vector2.Distance(item.Center, g.Center) <= g.Range)
				grabRange = System.Math.Max(grabRange, (int)Vector2.Distance(item.Center, player.Center) + 32);
		}
	}
}
