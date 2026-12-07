using ArcaneSyntax.Glyphs.Common;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Forms.Laser
{
	/// <summary>
	/// Laser: a fast beam like the Space Gun; triggers on the first creature or block. Casts faster than Projectile. Craft: 10 meteorite bars.
	/// </summary>
	public class LaserForm : FormGlyph
	{
		public override int Tier => 2;
		public override int ManaCost => 2;
		public override bool CarriesToAllies => true;   // carries buffs to allies
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 14;
		public override int PlaceholderIcon => ItemID.SpaceGun;
		public override Color InkColor => new(255, 90, 110);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments;

		public const float Speed = 14f;

		/// <summary>The beam hits at 95% (user, 2026-12-04: it outclassed the other tier-II forms).</summary>
		public const float Damage = 0.95f;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.MeteoriteBar, 10);

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			cast.DamageScale *= Damage;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			SpellBolt.Fire<LaserBeam>(cast, player.Center, dir * Speed);
			SoundEngine.PlaySound(SoundID.Item12, player.Center);
		}
	}
}
