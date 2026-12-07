using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>
	/// Wormhole: teleport to another player, like the Wormhole Potion. A bolt or Touch on an ally takes you to them; Self takes
	/// you to the nearest other player. Once per cast.
	/// </summary>
	public class WormholeEffect : EffectGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 5;
		public override int CastWeight => 2;
		public override SpellTarget Targets => SpellTarget.Self | SpellTarget.Ally;
		public override int PlaceholderIcon => ItemID.WormholePotion;
		public override bool IsPotion => true;   // a vanilla potion icon: listed with the potions
		public override Color InkColor => new(110, 200, 210);
		public override InkStyle InkStyle => InkStyle.Wind;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.WormholePotion, 3);

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			var me = cast.Caster;
			if (me.whoAmI != Main.myPlayer || !cast.FirstTime(this))
				return;
			var to = target.whoAmI != me.whoAmI ? target : Nearest(me);
			if (to == null || to.dead) {
				cast.Fizzle(this, me.Center);
				return;
			}
			InkPixels.Burst(me.Center, 60, 7f, InkStyle, InkColor, life: 34);
			me.UnityTeleport(to.position);
			InkPixels.Gather(to.Center, 70f, 60, 16, InkStyle, InkColor);
		}

		static Player Nearest(Player me) {
			Player best = null;
			float bestDist = float.MaxValue;
			foreach (var p in Main.ActivePlayers) {
				if (p.whoAmI == me.whoAmI || p.dead)
					continue;
				float d = Vector2.DistanceSquared(p.Center, me.Center);
				if (d < bestDist) {
					bestDist = d;
					best = p;
				}
			}
			return best;
		}
	}
}
