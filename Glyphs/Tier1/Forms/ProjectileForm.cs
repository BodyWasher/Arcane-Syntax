using ArcaneSyntax.Glyphs.Common;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Forms
{
	/// <summary>Projectile: flies to the cursor, triggers on the first creature or block.</summary>
	public class ProjectileForm : FormGlyph
	{
		public override int ManaCost => 1;
		public override GlyphSource Source => GlyphSource.Starter;
		public override bool CarriesToAllies => true;   // carries buffs to allies
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 22;
		public override int PlaceholderIcon => ItemID.MagicMissile;
		public override Color InkColor => new(90, 140, 210);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments;

		public const float Speed = 9f;


		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			SpellBolt.Fire<SpellBolt>(cast, player.Center, dir * Speed);
		}
	}
}
