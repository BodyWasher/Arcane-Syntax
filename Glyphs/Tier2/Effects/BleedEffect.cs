using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Status;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>
	/// Bleed: a wound doing 4 damage per second x book power for 5 s (+3 s per Extend). A custom wound (<see cref="BleedingNPC"/>) because vanilla Blood Butchered deals no damage;
	/// counts as a debuff for Retribution. Craft: bloody tear.
	/// </summary>
	public class BleedEffect : AfflictionEffect
	{
		public override int Tier => 2;
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.BloodMoonStarter;
		public override Color InkColor => new(190, 20, 30);
		public override InkStyle InkStyle => InkStyle.Blood;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.BloodMoonStarter);

		public const int DamagePerSecond = 4;

		protected override int Buff => BuffID.Bleeding;   // on a player: vanilla Bleeding (no regeneration)
		protected override int BaseSeconds => 5;
		protected override int SecondsPerExtend => 3;

		/// <summary>Own wound: damage per second from book power and Amplify; Accelerate makes it faster and shorter.</summary>
		protected override void AfflictCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			BleedingNPC.Apply(npc, (int)(DamagePerSecond * PowerFor(cast, stats)), Ticks(stats), Tempo(stats));
			for (int i = 0; i < 6; i++)
				Dust.NewDust(npc.position, npc.width, npc.height, DustID.Blood, 0f, 0f, 0, default, 1.2f);
		}
	}
}
