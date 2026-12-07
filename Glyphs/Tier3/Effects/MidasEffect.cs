using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects
{
	/// <summary>Midas: the vanilla Midas debuff, the creature drops more coins. 10 s, +5 s per Extend.</summary>
	public class MidasEffect : AfflictionEffect
	{
		public override int Tier => 3;
		public override int ManaCost => 2;
		public override int PlaceholderIcon => ItemID.GoldCoin;
		public override Color InkColor => new(250, 210, 80);
		public override InkStyle InkStyle => InkStyle.Holy;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.GoldCoin).AddIngredient(ItemID.SoulofLight, 3);

		public override AugmentStat AcceptedAugments => AugmentStat.Duration | AugmentStat.Radius;
		protected override int Buff => BuffID.Midas;
		protected override int BaseSeconds => 10;
		protected override int SecondsPerExtend => 5;

		protected override void AfflictCreature(SpellCast cast, NPC npc, GlyphStats stats) => npc.AddBuff(Buff, Ticks(stats));
	}
}
