using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Boulder
{
	/// <summary>
	/// A thrown magic rock rolls along the ground, bounces on bumps and crushes everything in its way (pierces by itself, up to 8 targets). Triggers on creatures, on the wall it hits and where it stops.
	/// Thrown toward the mouse, then gravity. Deals 250% but weighs 3 glyphs for cast speed.
	/// </summary>
	public class BoulderForm : FormGlyph
	{
		public override int Tier => 4;
		public override int ManaCost => 2;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 28;
		public override int PlaceholderIcon => ItemID.Boulder;
		public override Color InkColor => new(190, 170, 140);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments;   // Homing works, so it is allowed
		public override int CastWeight => 3;

		public const float BoulderDamage = 2.5f;

		public const float Speed = 36f;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.Boulder, 3);
			recipe.AddIngredient(ItemID.LihzahrdBrick, 10);
		}

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			// throw straight at the mouse, then gravity and rolling
			cast.DamageScale *= BoulderDamage;
			SpellBolt.Fire<BoulderBolt>(cast, player.Center, dir * Speed);
			SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.5f }, player.Center);
		}
	}
}
