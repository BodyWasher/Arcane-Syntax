using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects
{
	/// <summary>Recall: home, like a Magic Mirror. Self only. Craft: 3 recall potions.</summary>
	public class RecallEffect : EffectGlyph
	{
		public override int ManaCost => 10;
		public override SpellTarget Targets => SpellTarget.Self;
		public override int PlaceholderIcon => ItemID.RecallPotion;   // icon is the potion itself
		public override Color InkColor => new(150, 200, 255);
		public override InkStyle InkStyle => InkStyle.Wind;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.RecallPotion, 3);

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI != Main.myPlayer)
				return;
			Sparkle(target);
			// pixels scatter where the caster left and gather where they arrive
			Core.Visuals.InkPixels.Burst(target.Center, 60, 7f, InkStyle, InkColor, life: 34);
			target.RemoveAllGrapplingHooks();
			target.Spawn(PlayerSpawnContext.RecallFromItem);
			Core.Visuals.InkPixels.Gather(target.Center, 70f, 60, 16, InkStyle, InkColor);
			Sparkle(target);
		}

		static void Sparkle(Player p) {
			for (int i = 0; i < 30; i++)
				Dust.NewDust(p.position, p.width, p.height, DustID.MagicMirror, 0f, 0f, 150, default, 1.1f);
		}
	}
}
