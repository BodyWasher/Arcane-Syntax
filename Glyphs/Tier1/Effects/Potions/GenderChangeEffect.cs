using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Potions
{
	/// <summary>Gender Change: flips the caster's body type, like the vanilla potion. Self only, once per cast.</summary>
	public class GenderChangeEffect : EffectGlyph
	{
		public override int ManaCost => 3;
		public override bool IsPotion => true;
		public override SpellTarget Targets => SpellTarget.Self;
		public override int PlaceholderIcon => ItemID.GenderChangePotion;
		public override Color InkColor => new(255, 150, 220);
		public override InkStyle InkStyle => InkStyle.Arcane;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.GenderChangePotion, 3);

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI != Main.myPlayer || target.whoAmI != cast.Caster.whoAmI || !cast.FirstTime(this))
				return;
			target.Male = !target.Male;
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.SyncPlayer, -1, -1, null, target.whoAmI);
			SoundEngine.PlaySound(SoundID.Item6 with { Pitch = 0.5f, Volume = 0.6f }, target.Center);
			InkPixels.Burst(target.Center, 40, 4f, InkStyle, InkColor, life: 30);
		}
	}
}
