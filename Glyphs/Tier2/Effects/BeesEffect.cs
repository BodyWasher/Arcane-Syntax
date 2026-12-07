using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>
	/// Bees: 3 vanilla bees (+1 per Amplify) burst from where the spell lands and chase enemies on their own, like the Bee Gun.
	/// Each bee hits for 4 x book power. At most 12 bees per cast.
	/// </summary>
	public class BeesEffect : EffectGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 2;
		public override bool Harmful => true;
		public override EffectCategory Category => EffectCategory.Damage;
		public override SpellTarget Targets => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override AugmentStat AcceptedAugments => AugmentStat.Power;
		public override int PlaceholderIcon => ItemID.BeeWax;
		public override Color InkColor => new(250, 200, 60);
		public override InkStyle InkStyle => InkStyle.Nature;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.BeeWax, 10);

		public const int BaseBees = 3;
		public const float BeeDamage = 4f;
		public const int MaxPerCast = 12;

		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) => Release(cast, npc.Center, stats);

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) => Release(cast, tile.ToWorldCoordinates(), stats);

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) => Release(cast, world, stats);

		void Release(SpellCast cast, Vector2 at, GlyphStats stats) {
			var player = cast.Caster;
			if (player.whoAmI != Main.myPlayer)
				return;
			// Amplify adds bees, not damage per bee
			int damage = cast.MagicDamage(BeeDamage, stats with { Power = 0 });
			int bees = BaseBees + stats.Power;
			for (int i = 0; i < bees; i++) {
				if (!cast.TakeBudget(this, MaxPerCast))
					break;
				var vel = Main.rand.NextVector2Circular(4f, 4f);
				int type = player.strongBees && Main.rand.NextBool(3) ? ProjectileID.GiantBee : ProjectileID.Bee;
				int p = Projectile.NewProjectile(cast.Source, at, vel, type, damage, 0f, player.whoAmI);
				if (p < Main.maxProjectiles)
					Main.projectile[p].DamageType = Terraria.ModLoader.DamageClass.Magic;
			}
			SoundEngine.PlaySound(SoundID.Item97 with { Volume = 0.6f }, at);
		}
	}
}
