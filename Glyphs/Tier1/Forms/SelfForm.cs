using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Forms
{
	/// <summary>
	/// Self: effects hit the player. With Radius also creatures around (5 tiles + 5 per Radius): Ignite burns nearby enemies, Push scatters them. Damage -25% per Radius.
	/// </summary>
	public class SelfForm : FormGlyph
	{
		public override int ManaCost => 0;
		public override GlyphSource Source => GlyphSource.Starter;
		public override SpellTarget Produces => SpellTarget.Self;
		public override int UseTime => 28;
		public override int PlaceholderIcon => ItemID.ManaCrystal;
		public override Color InkColor => new(90, 140, 210);
		public override AugmentStat AcceptedAugments => AugmentStat.Radius;
		public override bool CentersOnCaster => true;

		public override SpellTarget ProducesWith(GlyphStats stats) =>
			stats.Radius > 0 ? SpellTarget.Self | SpellTarget.Creature | SpellTarget.Ally
			: stats.Chain > 0 ? SpellTarget.Self | SpellTarget.Creature : Produces;

		public static float AreaRadius(int radius) => (5 + 5 * radius) * 16f;   // Radius I is 10 tiles, Radius II 15

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			cast.HitPlayer(player);
			int radius = cast.Spell.FormStats.Radius;
			if (radius > 0) {
				cast.DamageScale *= cast.Spell.FormStats.SpreadPenalty;
				cast.DigChance *= cast.Spell.FormStats.SpreadPenalty;
				float r = AreaRadius(radius);
				foreach (var npc in Main.ActiveNPCs)
					if (SpellCast.CanTarget(npc) && SpellCast.Reach(npc, player.Center) <= r)
						cast.HitNPC(npc);
				// other players in the circle: potion buffs and Illuminate go to everyone nearby
				foreach (var p in Main.ActivePlayers)
					if (p.whoAmI != player.whoAmI && !p.dead && Vector2.Distance(p.Center, player.Center) <= r)
						cast.HitPlayer(p);
				for (int i = 0; i < 32; i++) {
					Core.Visuals.InkSparks.Spawn(player.Center + Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 32f) * r, Vector2.Zero, cast.Spell.Ink, 1f, Core.Visuals.InkSparks.Motion.Float, glow: true);
				}
			}
			for (int i = 0; i < 16; i++) {
				var v = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 16f) * 2.5f;
				Core.Visuals.InkSparks.Spawn(player.Center, v, cast.Spell.Ink, 1f, Core.Visuals.InkSparks.Motion.Float);
			}
		}
	}
}
