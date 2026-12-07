using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Spear
{
	/// <summary>
	/// Flight like the vanilla Daybreak (projectile 636), twice as fast: straight, then X x0.995 and +0.15 down per update. A hit deals <see cref="HitDamage"/> (the chain on the target); the spear sticks into the creature (or block) and after <see cref="SpearBolt.FuseTicks"/> explodes: the whole chain at <see cref="BlastDamage"/> on everything around (3 tiles, +2 per Radius).
	/// Has a body, like Boomerang.
	/// </summary>
	public class SpearForm : FormGlyph
	{
		public override int Tier => 4;
		public override int ManaCost => 4;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 18;
		public override int PlaceholderIcon => ItemID.DayBreak;
		public override Color InkColor => new(255, 150, 60);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments;

		/// <summary>Damage of the spear hit.</summary>
		public const float HitDamage = 1.55f;

		/// <summary>Damage of the stuck spear's blast (of full damage, not of the hit).</summary>
		public const float BlastDamage = 1.2f;

		/// <summary>Speed per update: 4 updates per tick, 40 px/tick, twice Daybreak.</summary>
		public const float Speed = 10f;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.FragmentSolar, 10);

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			cast.DamageScale *= HitDamage;
			SpellBolt.Fire<SpearBolt>(cast, player.Center + dir * 10f, dir * Speed);
			SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.2f }, player.Center);
		}
	}
}
