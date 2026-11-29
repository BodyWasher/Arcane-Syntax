using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects
{
	/// <summary>8 x book power damage, +25% per debuff on the target (up to 4). Hang debuffs first, then strike.</summary>
	public class RetributionEffect : StrikeEffect
	{
		public override bool Rapid => true;
		public override int Tier => 3;
		public override int ManaCost => 3;
		public override int PlaceholderIcon => ItemID.DarkShard;
		public override Color InkColor => new(160, 60, 120);
		public override InkStyle InkStyle => InkStyle.Shadow;
		public override int CastWeight => 2;

		public const int BaseDamage = 8;
		public const float PerDebuff = 0.25f;
		public const int MaxDebuffs = 4;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.SoulofNight, 5);
			recipe.AddIngredient(ItemID.DarkShard);
		}

		public static int Debuffs(NPC npc) {
			int count = 0;
			for (int i = 0; i < NPC.maxBuffs; i++)
				if (npc.buffType[i] > 0 && npc.buffTime[i] > 0 && Main.debuff[npc.buffType[i]])
					count++;
			if (Core.Status.BleedingNPC.IsBleeding(npc))
				count++;   // bleed is its own wound, not a vanilla buff
			return System.Math.Min(count, MaxDebuffs);
		}

		protected override float Base => BaseDamage;
		protected override float Knockback => 3f;
		protected override float BaseAgainst(NPC npc) => BaseDamage * (1f + PerDebuff * Debuffs(npc));

		protected override void StrikeCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			base.StrikeCreature(cast, npc, stats);
			int debuffs = Debuffs(npc);
			for (int i = 0; i < 4 * debuffs; i++) {
				var d = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Shadowflame, 0f, 0f, 0, default, 1.2f);
				d.noGravity = true;
			}
		}
	}
}
