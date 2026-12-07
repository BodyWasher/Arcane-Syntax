using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Barrier
{
	/// <summary>Barrier: a shield of <see cref="BarrierPlayer.MaxShield"/> HP for 30 s (+10 s per Extend); a recast only refills it.
	/// Self only (the shield lives on its owner's client); one per spell, shares the Heal key.</summary>
	public class BarrierEffect : EffectGlyph
	{
		public override EffectCategory Category => EffectCategory.Buffs;
		public override int Tier => 5;
		public override int ManaCost => 12;
		public override int CastWeight => 4;
		public override bool WeightIgnoresBook => true;
		public override string OncePerSpell => "Heal";
		public override SpellTarget Targets => SpellTarget.Self | SpellTarget.Ally;
		public override bool Shared => true;
		public override AugmentStat AcceptedAugments => AugmentStat.Duration;
		public override int PlaceholderIcon => ItemID.PaladinsShield;
		public override Color InkColor => new(215, 205, 255);
		public override InkStyle InkStyle => InkStyle.Holy;

		public const int BaseTicks = 30 * 60;
		public const int TicksPerExtend = 10 * 60;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.PaladinsShield);
			recipe.AddIngredient(ItemID.LunarBar, 3);
		}

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI == Main.myPlayer)
				target.GetModPlayer<BarrierPlayer>().Give(BaseTicks + TicksPerExtend * stats.Duration);
		}
	}
}
