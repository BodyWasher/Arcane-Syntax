using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Effects
{
	/// <summary>-40 defense for 5 s (+2 s per Extend).</summary>
	public class BetsysCurseEffect : AfflictionEffect
	{
		public override int Tier => 4;
		public override int ManaCost => 2;
		public override int PlaceholderIcon => ItemID.DefenderMedal;
		public override Color InkColor => new(230, 120, 40);
		public override InkStyle InkStyle => InkStyle.Fire;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.DefenderMedal, 50);

		// -40 defense: no damage over time, so Amplify and Accelerate have nothing to act on
		public override AugmentStat AcceptedAugments => AugmentStat.Duration | AugmentStat.Radius;
		protected override int Buff => BuffID.BetsysCurse;
		protected override int BaseSeconds => 5;
		protected override int SecondsPerExtend => 2;

		protected override void AfflictCreature(SpellCast cast, NPC npc, GlyphStats stats) => npc.AddBuff(Buff, Ticks(stats));
	}
}
