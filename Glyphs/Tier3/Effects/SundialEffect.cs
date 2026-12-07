using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects
{
	/// <summary>
	/// Sundial: speeds time up to dawn like the Enchanted Sundial, sharing its cooldown (the world's, 8 days). Self only.
	/// </summary>
	public class SundialEffect : EffectGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 20;
		public override int CastWeight => 3;
		public override SpellTarget Targets => SpellTarget.Self;
		public override int PlaceholderIcon => ItemID.Sundial;
		public override Color InkColor => new(255, 220, 120);
		public override InkStyle InkStyle => InkStyle.Holy;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Sundial);

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI != cast.Caster.whoAmI || target.whoAmI != Main.myPlayer || !cast.FirstTime(this))
				return;
			if (Main.sundialCooldown > 0 || Main.fastForwardTimeToDawn) {
				cast.Fizzle(this, target.Center);
				return;
			}
			Main.Sundialing();
			SoundEngine.PlaySound(SoundID.Item4 with { Pitch = 0.3f }, target.Center);
			InkPixels.Burst(target.Center, 80, 6f, InkStyle, InkColor, -Vector2.UnitY, 3.2f, 40);
		}
	}
}
