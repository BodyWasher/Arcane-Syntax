using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects
{
	/// <summary>Oil: the vanilla Oiled debuff, the target takes more damage from fire. Oil, then Ignite.</summary>
	public class OilEffect : AfflictionEffect
	{
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.Gel;
		public override Color InkColor => new(70, 60, 40);
		public override InkStyle InkStyle => InkStyle.Earth;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Gel, 10).AddIngredient(ItemID.Bottle);

		// no damage of its own: only duration and area mean something
		public override AugmentStat AcceptedAugments => AugmentStat.Duration | AugmentStat.Radius;
		protected override int Buff => BuffID.Oiled;
		protected override int BaseSeconds => 10;
		protected override int SecondsPerExtend => 5;

		protected override void AfflictCreature(SpellCast cast, NPC npc, GlyphStats stats) => npc.AddBuff(Buff, Ticks(stats));
	}
}
