using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Core.Glyphs.Families
{
	/// <summary>
	/// Family "Boon", healing (docs/guide/spells.md): Heal I-III; a glyph sets only the HP. A target is healed at most once per cast,
	/// with fatigue (<see cref="Status.HealFatigue"/>); Amplify does not apply. One Heal per spell, weight not forgiven by the book.
	/// </summary>
	public abstract class HealingEffect : EffectGlyph
	{
		public override bool Shared => true;
		public override SpellTarget Targets => SpellTarget.Self | SpellTarget.Ally | SpellTarget.Creature;
		public override AugmentStat AcceptedAugments => AugmentStat.Radius;
		public override bool WeightIgnoresBook => true;
		public override string OncePerSpell => "Heal";

		public const float SpreadTiles = 3f;
		public const float SpreadTilesPerRadius = 2f;

		/// <summary>HP healed without Amplify.</summary>
		protected abstract int Amount { get; }

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			HealPlayer(cast, target);
			if (stats.Radius > 0)
				foreach (var p in Main.ActivePlayers)
					if (p != target && !p.dead && Vector2.Distance(p.Center, target.Center) <= Range(stats))
						HealPlayer(cast, p);
		}

		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) {
			if (cast.FirstTime(("heal npc", npc.whoAmI))) {
				// creatures tire of healing like players do
				int amount = System.Math.Max(1, (int)System.Math.Round(Amount * Status.HealFatigue.TakeNPC(npc)));
				Net.NpcSync.Heal(npc, amount);
				Sparkle(npc.position, npc.width, npc.height);
			}
			if (stats.Radius > 0)
				foreach (var p in Main.ActivePlayers)
					if (!p.dead && Vector2.Distance(p.Center, npc.Center) <= Range(stats))
						HealPlayer(cast, p);
		}

		static float Range(GlyphStats stats) => 16f * (SpreadTiles + SpreadTilesPerRadius * (stats.Radius - 1));

		/// <summary>Heals a player once per cast, with fatigue.</summary>
		void HealPlayer(SpellCast cast, Player target) {
			if (!cast.FirstTime(("heal player", target.whoAmI)))
				return;
			int heal = System.Math.Max(1, (int)System.Math.Round(Amount * Status.HealFatigue.Take(target)));
			if (target.whoAmI == Main.myPlayer)
				target.Heal(heal);
			else
				Projectile.NewProjectile(cast.Source, target.Center, Vector2.Zero, ProjectileID.SpiritHeal, 0, 0f, cast.Caster.whoAmI, target.whoAmI, heal);
			Sparkle(target.position, target.width, target.height);
			RiseLight(target);
		}

		/// <summary>Soft light sparks and hearts rise around the healed target and fly away.</summary>
		void RiseLight(Entity who) {
			if (Main.dedServ)
				return;
			for (int i = 0; i < 18; i++)
				Visuals.InkSparks.Spawn(who.position + new Vector2(Main.rand.NextFloat(who.width), Main.rand.NextFloat(who.height)),
					new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), -Main.rand.NextFloat(0.3f, 1.4f)), Color.Lerp(InkColor, Color.White, Main.rand.NextFloat(0.3f, 0.7f)),
					Main.rand.NextFloat(0.6f, 1f), Visuals.InkSparks.Motion.Rise, glow: true);
			Visuals.HealHearts.Spawn(who, Main.rand.Next(3, 6));   // hearts of varied size
		}

		static void Sparkle(Vector2 pos, int w, int h) {
			for (int i = 0; i < 10; i++) {
				var d = Dust.NewDustDirect(pos, w, h, DustID.HealingPlus, 0f, -1.5f, 100, default, 1.1f);
				d.noGravity = true;
			}
		}
	}
}
