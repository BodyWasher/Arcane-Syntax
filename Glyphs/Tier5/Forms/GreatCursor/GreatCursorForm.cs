using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Forms.GreatCursor
{
	/// <summary>
	/// Great Cursor (tier-5 form): a strike right at the cursor at any range, once per click (<see cref="FormGlyph.ClickOnly"/>).
	/// Quick clicks build heat (<see cref="GreatCursorPlayer"/>) that scales damage from <see cref="MinDamage"/> to
	/// <see cref="MaxDamage"/>; clicks are capped at one per <see cref="UseTime"/> ticks. Hits the creature under the cursor,
	/// else the block or point. Radius hits every creature in a circle, Split adds strikes around the cursor.
	/// </summary>
	public class GreatCursorForm : FormGlyph
	{
		public override int Tier => 5;
		public override int ManaCost => 3;
		public override int UseTime => 6;
		public override bool IgnoresWeight => true;
		public override bool ClickOnly => true;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override AugmentStat AcceptedAugments => AugmentStat.Split | AugmentStat.Radius | AugmentStat.Duration | AugmentStat.Homing | AugmentStat.Shatter;
		public override int PlaceholderIcon => ItemID.LastPrism;
		public override Color InkColor => new(255, 120, 90);

		public const float MinDamage = 0.75f, MaxDamage = 1.4f;
		/// <summary>How far from the cursor still counts as under it, the extra per Radius, and the Homing snap range (px).</summary>
		public const float Reach = 22f, ReachPerRadius = 48f, HomingReach = 120f;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.LastPrism);

		public override void Cast(SpellCast cast) {
			var stats = cast.Spell.FormStats;
			int heat = cast.Caster.GetModPlayer<GreatCursorPlayer>().Click(GreatCursorPlayer.Window + 12 * stats.Duration);
			cast.DamageScale *= MathHelper.Lerp(MinDamage, MaxDamage, heat / (float)GreatCursorPlayer.MaxHeat) * stats.SpreadPenalty;
			cast.DigChance *= stats.SpreadPenalty;
			int parts = GlyphStats.SplitParts(stats.Split);
			for (int i = 0; i < parts; i++) {
				// Split: the extra strikes go in a ring around the cursor
				var at = cast.Aim + (i == 0 ? Vector2.Zero : (MathHelper.TwoPi * i / (parts - 1) + Main.rand.NextFloat(0.6f)).ToRotationVector2() * 56f);
				Strike(cast, at, stats, heat);
			}
		}

		static void Strike(SpellCast cast, Vector2 at, GlyphStats stats, int heat) {
			if (cast.Caster.whoAmI == Main.myPlayer) {
				float reach = Reach + ReachPerRadius * stats.Radius;
				bool any = false;
				if (stats.Radius > 0) {
					if (stats.Homing > 0) {
						NPC anchor = null;
						float bestDist = System.Math.Max(reach, HomingReach);
						foreach (var npc in Main.ActiveNPCs) {
							float d = Near(npc, at);
							if (SpellCast.CanTarget(npc) && d <= bestDist) {
								anchor = npc;
								bestDist = d;
							}
						}
						if (anchor != null)
							at = anchor.Center;
					}
					foreach (var npc in Main.ActiveNPCs)
						if (SpellCast.CanTarget(npc) && Near(npc, at) <= reach && cast.FirstTime(("cursor", npc.whoAmI))) {
							cast.HitNPC(npc);
							Shards(cast, npc, stats);
							any = true;
						}
				}
				else {
					NPC best = null;
					float bestDist = stats.Homing > 0 ? HomingReach : reach;
					foreach (var npc in Main.ActiveNPCs) {
						float d = Near(npc, at);
						if (SpellCast.CanTarget(npc) && d <= bestDist) {
							best = npc;
							bestDist = d;
						}
					}
					if (best != null && cast.FirstTime(("cursor", best.whoAmI))) {
						cast.HitNPC(best);
						Shards(cast, best, stats);
						any = true;
						if (stats.Homing > 0)
							at = best.Center;   // put the flash on the enemy the strike snapped to
					}
				}
				if (!any) {
					var tile = at.ToTileCoordinates();
					if (WorldGen.InWorld(tile.X, tile.Y) && WorldGen.SolidTile(tile.X, tile.Y))
						cast.HitTile(tile);
					else
						cast.HitPoint(at);
				}
			}
			CursorStrike.Spawn(cast, at, heat, stats.Radius);
		}

		/// <summary>Shatter: shards carrying the chain, fired from the player through the target.</summary>
		static void Shards(SpellCast cast, NPC npc, GlyphStats stats) {
			if (stats.Shatter > 0)
				Common.SpellBolt.ShardsFrom(cast, npc.Center, npc.Center - cast.Caster.Center, stats.Shatter, npc.whoAmI);
		}

		/// <summary>Distance from a point to the creature's hitbox (0 inside).</summary>
		static float Near(NPC npc, Vector2 at) {
			var r = npc.Hitbox;
			float dx = System.Math.Max(System.Math.Max(r.Left - at.X, 0f), at.X - r.Right);
			float dy = System.Math.Max(System.Math.Max(r.Top - at.Y, 0f), at.Y - r.Bottom);
			return System.MathF.Sqrt(dx * dx + dy * dy);
		}
	}

	/// <summary>Great Cursor heat: steps built by quick clicks, cooling in pauses. Owner's client only.</summary>
	public class GreatCursorPlayer : ModPlayer
	{
		public const int MaxHeat = 10;
		/// <summary>A click within this many ticks of the last raises heat; after that heat drops one step every <see cref="CoolEvery"/> ticks.</summary>
		public const int Window = 24, CoolEvery = 6;

		public int Heat { get; private set; }
		uint lastClick;
		int window = Window;

		/// <summary>Registers a click: heat +1 up to the max; <paramref name="hold"/> is how many ticks heat holds without clicks (Extend).</summary>
		public int Click(int hold) {
			Heat = System.Math.Min(MaxHeat, Heat + 1);
			lastClick = Main.GameUpdateCount;
			window = hold;
			return Heat;
		}

		public override void PostUpdate() {
			uint since = Main.GameUpdateCount - lastClick;
			if (Heat > 0 && since > window && since % CoolEvery == 0)
				Heat--;
		}
	}
}
