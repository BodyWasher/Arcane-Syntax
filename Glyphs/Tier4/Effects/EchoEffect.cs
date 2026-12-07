using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Effects
{
	/// <summary>
	/// Flow effect: everything to the right fires now and again after 1 s at 50% at the same spot. Extend adds a repeat (each half the previous), up to three.
	/// Right after the form it repeats the whole chain; mid-chain only the tail ("Harm, Echo, Explosion" echoes just the Explosion). One per spell: two Echoes would multiply repeats.
	/// </summary>
	public class EchoEffect : FlowEffect
	{
		public override int Tier => 4;
		public override int ManaCost => 3;
		public override AugmentStat AcceptedAugments => AugmentStat.Duration;
		public override int PlaceholderIcon => ItemID.Ectoplasm;
		public override Color InkColor => new(200, 240, 255);
		public override InkStyle InkStyle => InkStyle.Wind;
		public override string[] LegacyNames => new[] { "EchoAugment" };

		public const int Ticks = 60;
		public const float Damage = 0.5f;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.EchoCoating, 5);
			recipe.AddIngredient(ItemID.Ectoplasm, 3);
		}

		public override bool Flow(SpellCast cast, SpellHit hit, int next, GlyphStats stats) {
			var later = hit.Freeze();
			int repeats = 1 + stats.Duration;
			for (int k = 1; k <= repeats; k++)
				Telegraph(cast, later, Ticks, Ticks * (k - 1));
			for (int k = 1; k <= repeats; k++) {
				var echo = cast.Fork();
				echo.DamageScale *= System.MathF.Pow(Damage, k);
				echo.DigChance *= System.MathF.Pow(Damage, k);   // a weaker copy digs like an area, not at once
				SpellScheduler.After(Ticks * k, () => {
					if (echo.Caster.active && !echo.Caster.dead)
						echo.RunFrom(next, later.Refresh());
				});
			}
			return true;
		}
	}
}
