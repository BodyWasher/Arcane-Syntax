using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Forms.Meteor
{
	/// <summary>A bolt falls from the sky onto the cursor, like the Meteor Staff, 120% damage. Down to the cursor height it flies through blocks (so it does not hit a cave ceiling), then acts like a normal bolt.</summary>
	public class MeteorForm : FormGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 1;
		public override GlyphSource Source => GlyphSource.Found;
		public override GlyphLoot Loot => new() { ChestStyle = 4, Depth = LootDepth.Underground, ChestChance = 0.2f };
		public override bool CarriesToAllies => true;   // buff on a friend
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 20;
		public override int PlaceholderIcon => ItemID.MeteorStaff;
		public override Color InkColor => new(255, 120, 40);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments;

		/// <summary>Speed per step; 2 steps per tick, 32 px/tick.</summary>
		public const float Speed = 16f;
		public const float Height = 80 * 16f;

		public const float Damage = 1.2f;

		public override void Cast(SpellCast cast) {
			var aim = cast.Aim;
			cast.DamageScale *= Damage;
			var from = aim + new Vector2(Main.rand.NextFloat(-120f, 120f), -Height);
			var velocity = (aim - from).SafeNormalize(Vector2.UnitY) * Speed;
			foreach (var bolt in SpellBolt.Fire<MeteorBolt>(cast, from, velocity))
				bolt.Projectile.ai[2] = aim.Y;
			SoundEngine.PlaySound(SoundID.Item88, cast.Caster.Center);
		}
	}
}
