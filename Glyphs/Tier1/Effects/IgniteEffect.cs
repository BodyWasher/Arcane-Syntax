using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Status;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects
{
	/// <summary>Ignite: the On Fire! debuff; Hellfire with Amplify; Extend lengthens it.</summary>
	public class IgniteEffect : AfflictionEffect
	{
		public override int ManaCost => 1;
		public override GlyphSource Source => GlyphSource.Starter;
		public override int PlaceholderIcon => ItemID.Fireblossom;
		public override Color InkColor => new(240, 140, 40);
		public override InkStyle InkStyle => InkStyle.Fire;

		protected override int Buff => BuffID.OnFire;
		protected override int StrongBuff => BuffID.OnFire3;   // Hellfire with Amplify
		protected override int BaseSeconds => 4;
		protected override int SecondsPerExtend => 3;

		/// <summary>Steam damage (tier 1 base like Harm; book power and Amplify apply on top).</summary>
		public const int SteamDamage = 6;

		/// <summary>Steam reaction: a wet target boils instead of igniting: steam damage to everything around, the wetness is removed.</summary>
		protected override void AfflictCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			if (!Reactions.IsWet(npc)) {
				base.AfflictCreature(cast, npc, stats);
				return;
			}
			Reactions.Dry(npc);
			float range = 16f * Reactions.SteamTiles;
			foreach (var other in Main.ActiveNPCs)
				if (SpellCast.CanTarget(other) && SpellCast.Reach(other, npc.Center) <= range)
					cast.Strike(other, cast.MagicDamage(SteamDamage, stats), 1f);
			for (int i = 0; i < 24; i++)
				Dust.NewDustPerfect(npc.Center, DustID.Smoke, Main.rand.NextVector2Circular(range / 12f, range / 12f), 80, Color.WhiteSmoke, 1.6f);
			Reactions.Show(npc, "Steam", new Color(230, 230, 240), SoundID.LiquidsWaterLava);
		}
	}
}
