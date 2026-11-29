using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Daybreak
{
	/// <summary>Daybreak: damage over time that ramps from x1 to x3 over the debuff (<see cref="BaseDps"/> x book power x Amplify); a recast extends it and keeps the heat.
	/// 5 s (+2 s per Extend); players get vanilla Hellfire. Visuals: <see cref="DaybreakNPC"/>.</summary>
	public class DaybreakEffect : AfflictionEffect
	{
		public override int Tier => 5;
		public override int ManaCost => 3;
		public override int PlaceholderIcon => ItemID.DayBreak;
		public override Color InkColor => new(255, 170, 60);
		public override InkStyle InkStyle => InkStyle.Fire;

		/// <summary>HP per second at book power x1 at the start; x<see cref="DaybreakNPC.MaxHeat"/> at the end.</summary>
		public const float BaseDps = 12f;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.DayBreak);

		protected override int Buff => BuffID.OnFire3;
		protected override int BaseSeconds => 5;
		protected override int SecondsPerExtend => 2;

		protected override void AfflictCreature(SpellCast cast, NPC npc, GlyphStats stats) =>
			DaybreakNPC.Apply(npc, BaseDps * PowerFor(cast, stats) * Tempo(stats), Ticks(stats));
	}
}
