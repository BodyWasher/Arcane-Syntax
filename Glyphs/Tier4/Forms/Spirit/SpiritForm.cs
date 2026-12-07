using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Spirit
{
	/// <summary>
	/// A ghost wisp that homes on the nearest enemy; after a hit it hops to the next one (up to 3 targets in all), firing the whole chain on each at 200%. Pierce adds hops.
	/// Accelerates from 6 to 16 px/tick; 0.5 s after the first hit it returns to the first target and hits it again.
	/// </summary>
	public class SpiritForm : FormGlyph
	{
		public override int Tier => 4;
		public override int ManaCost => 2;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override bool HomesBySelf => true;   // Split parts deal 25%, as with Homing

		public override int UseTime => 24;
		public override int PlaceholderIcon => ItemID.SpectreStaff;
		public override Color InkColor => new(170, 230, 255);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments;   // Homing works, so it is allowed

		public const float Speed = 9f;   // start speed, then it accelerates (SpiritBolt)

		/// <summary>Damage of each hit (user: 180%, faster flight).</summary>
		public const float Damage = 1.8f;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Ectoplasm, 3);

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			cast.DamageScale *= Damage;
			SpellBolt.Fire<SpiritBolt>(cast, player.Center, dir * Speed);
			SoundEngine.PlaySound(SoundID.Item8 with { Pitch = 0.4f }, player.Center);
		}
	}
}
