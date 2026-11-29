using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Status;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;

namespace ArcaneSyntax.Glyphs.Tier3.Effects
{
	/// <summary>Cursed Inferno plus Ichor (damage over time and -defense) for 4 s, +2 s per Extend.</summary>
	public class BlightEffect : AfflictionEffect
	{
		public override int Tier => 3;
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.CursedFlame;
		public override Color InkColor => new(150, 230, 60);
		public override InkStyle InkStyle => InkStyle.Nature;

		public const string EssenceGroup = "ArcaneSyntax:BlightEssence";

		public override void AddRecipeGroups() =>
			RecipeGroup.RegisterGroup(EssenceGroup, new RecipeGroup(
				() => Language.GetTextValue("Mods.ArcaneSyntax.RecipeGroups.IchorOrCursedFlame"), ItemID.CursedFlame, ItemID.Ichor));

		public override void Essence(Recipe recipe) => recipe.AddRecipeGroup(EssenceGroup, 5);

		protected override int Buff => BuffID.CursedInferno;
		protected override int BaseSeconds => 4;
		protected override int SecondsPerExtend => 2;

		/// <summary>Applies both debuffs; the ichor lasts as long as the flames.</summary>
		protected override void AfflictCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			base.AfflictCreature(cast, npc, stats);
			npc.AddBuff(BuffID.Ichor, Ticks(stats) * Tempo(stats));
		}

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			base.OnPlayer(cast, target, stats);
			GiveDebuff(target, BuffID.Ichor, Ticks(stats) * Tempo(stats));
		}
	}
}
