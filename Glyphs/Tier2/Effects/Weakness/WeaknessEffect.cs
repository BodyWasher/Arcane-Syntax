using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier2.Effects.Weakness
{
	/// <summary>
	/// Weakness: the creature deals 40% less damage (bosses 10% less) for 6 s (+3 s per Extend), by contact and by its own
	/// shots. On a player: vanilla Weak.
	/// </summary>
	public class WeaknessEffect : AfflictionEffect
	{
		public override int Tier => 2;
		public override int ManaCost => 2;
		public override int PlaceholderIcon => ItemID.Bone;
		public override Color InkColor => new(150, 140, 170);
		public override InkStyle InkStyle => InkStyle.Shadow;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Bone, 20).AddIngredient(ItemID.Deathweed, 2);

		public override AugmentStat AcceptedAugments => AugmentStat.Duration | AugmentStat.Radius;
		protected override int Buff => ModContent.BuffType<WeakenedBuff>();
		protected override int PlayerBuff => BuffID.Weak;
		protected override int BaseSeconds => 6;
		protected override int SecondsPerExtend => 3;

		protected override void AfflictCreature(SpellCast cast, NPC npc, GlyphStats stats) => npc.AddBuff(Buff, Ticks(stats));
	}

	/// <summary>The creature's weakness: a vanilla-style debuff, so it is synced like any NPC buff.</summary>
	public class WeakenedBuff : ModBuff
	{
		public override string Texture => $"Terraria/Images/Buff_{BuffID.Weak}";

		public override void SetStaticDefaults() => Main.debuff[Type] = true;
	}

	/// <summary>A weakened creature hits softer: −40%, bosses −10%.</summary>
	public class WeakenedNPC : GlobalNPC
	{
		public const float Cut = 0.4f;
		public const float BossCut = 0.1f;

		public static float Multiplier(NPC npc) => npc.boss ? 1f - BossCut : 1f - Cut;

		public override void ModifyHitPlayer(NPC npc, Player target, ref Player.HurtModifiers modifiers) {
			if (npc.HasBuff<WeakenedBuff>())
				modifiers.FinalDamage *= Multiplier(npc);
		}

		public override void ModifyHitNPC(NPC npc, NPC target, ref NPC.HitModifiers modifiers) {
			if (npc.HasBuff<WeakenedBuff>())
				modifiers.FinalDamage *= Multiplier(npc);
		}
	}

	/// <summary>A shot fired by a weakened creature is weakened too (remembered at spawn).</summary>
	public class WeakenedProjectile : GlobalProjectile
	{
		public override bool InstancePerEntity => true;

		float multiplier = 1f;

		public override void OnSpawn(Projectile projectile, IEntitySource source) {
			if (source is EntitySource_Parent { Entity: NPC npc } && npc.HasBuff<WeakenedBuff>())
				multiplier = WeakenedNPC.Multiplier(npc);
		}

		public override void ModifyHitPlayer(Projectile projectile, Player target, ref Player.HurtModifiers modifiers) {
			if (multiplier < 1f)
				modifiers.FinalDamage *= multiplier;
		}
	}
}
