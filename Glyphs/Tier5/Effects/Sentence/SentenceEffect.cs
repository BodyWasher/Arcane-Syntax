using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Sentence
{
	/// <summary>Sentence (mark): a seal for 3 s (+2 s per Extend) stores all damage the creature takes from any source; then a blade strikes for <see cref="Share"/> of it (x1.5 per Amplify).
	/// A marked creature is not re-marked until the sentence is carried out. Visuals: <see cref="SentencedNPC"/>, <see cref="SentenceBlade"/>.</summary>
	public class SentenceEffect : MarkEffect
	{
		public override int Tier => 5;
		public override int ManaCost => 4;
		public override int CastWeight => 2;
		public override bool Harmful => true;
		public override int PlaceholderIcon => ItemID.BrokenHeroSword;
		public override Color InkColor => new(255, 120, 90);
		public override InkStyle InkStyle => InkStyle.Blood;

		public const float Share = 0.3f;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.BrokenHeroSword);

		protected override int BaseTicks => 180;

		protected override void MarkCreature(SpellCast cast, NPC npc, GlyphStats stats) =>
			SentencedNPC.Mark(npc, cast, Ticks(stats), Share * ShareScale(stats));
	}
}
