using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Nebula
{
	/// <summary>
	/// Inspired by Nebula Blaze (pink orb only): a slow heavy orb (15 px/tick) with a double spiral of sparks that notices an enemy within ~16 tiles in line of sight and curves toward it.
	/// One target, but strong: <see cref="NebulaDamage"/>. Slow cast.
	/// </summary>
	public class NebulaForm : FormGlyph
	{
		public override int Tier => 4;
		public override int ManaCost => 4;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override bool HomesBySelf => true;   // turns toward targets by itself: Split parts deal 25%, as with Homing

		public override int UseTime => Main.rand.Next(10, 13);   // 10-12 at random: some casts come faster, some slower (user)
		public override int PlaceholderIcon => ItemID.NebulaBlaze;
		public override Color InkColor => new(235, 90, 200);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments;

		/// <summary>Damage for a single target and a slow cast: above normal.</summary>
		public const float NebulaDamage = 1.5f;

		/// <summary>Speed per update (3 updates per tick).</summary>
		public const float Speed = 5f;

		/// <summary>Random launch spread (rad), like Shards: orbs diverge, then curve in.</summary>
		public const float Spread = 0.2f;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.FragmentNebula, 10);

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			cast.DamageScale *= NebulaDamage;
			var v = dir.RotatedBy(Main.rand.NextFloat(-Spread, Spread)) * Speed * Main.rand.NextFloat(0.9f, 1.1f);
			SpellBolt.Fire<NebulaBolt>(cast, player.Center + dir * 12f, v);
			SoundEngine.PlaySound(SoundID.Item20, player.Center);
		}
	}
}
