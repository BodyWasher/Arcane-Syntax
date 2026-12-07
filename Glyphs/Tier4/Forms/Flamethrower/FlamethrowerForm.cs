using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Flamethrower
{
	/// <summary>
	/// Like the vanilla Flamethrower: a flame every 6 ticks, ~42 tiles (9.8 px x 3 updates per tick, 60 updates at full speed, then it slows), the cloud grows 26 to 86 px; ignores 15 defense.
	/// Passes through everyone (each is hit once), each flame deals 85%. Creatures only; stops at walls and burns out. The most mana-hungry form: the whole chain's mana 10 times a second.
	/// </summary>
	public class FlamethrowerForm : FormGlyph
	{
		public override int Tier => 4;
		public override int ManaCost => 2;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;   // at a wall it hits the block (digs)
		public override int UseTime => 6;
		public override int ScrollBurst => 60;   // a scroll fires a second of flame
		public override int PlaceholderIcon => ItemID.ElfMelter;
		public override Color InkColor => new(255, 130, 60);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments & ~AugmentStat.Pierce;   // the flame hits everything on its path and lives 24 ticks

		/// <summary>Speed per update: vanilla 7 (shootSpeed) x 1.4 for +40% range; the flame makes 3 updates per tick.</summary>
		public const float Speed = 9.8f;

		/// <summary>Ignores defense like the vanilla flame (Projectile 85: ArmorPenetration 15).</summary>
		public const int ArmorPenetration = 15;
		public const float FlameDamage = 0.85f;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.Flamethrower);
			recipe.AddIngredient(ItemID.Gel, 50);
		}

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			cast.DamageScale *= FlameDamage;
			cast.DigChance *= FlameDamage;   // a rapid form digs by area: one pickaxe hit per block with its per-hit share
			cast.ArmorPenetration += ArmorPenetration;
			SpellBolt.Fire<FlameBolt>(cast, player.Center + dir * 16f, dir.RotatedByRandom(0.07f) * Speed * Main.rand.NextFloat(0.9f, 1.1f));
			if (Main.GameUpdateCount % 18 == 0)
				SoundEngine.PlaySound(SoundID.Item34 with { Volume = 0.6f }, player.Center);
		}
	}
}
