using ArcaneSyntax.Glyphs.Common;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Forms.Wisp
{
	/// <summary>
	/// Wisp: a slow bolt steered by the cursor while the button is held; triggers on the first creature or block. Find only (surface chests).
	/// </summary>
	public class WispForm : FormGlyph
	{
		public override int ManaCost => 1;
		public override GlyphSource Source => GlyphSource.Found;
		public override GlyphLoot Loot => new() { ChestStyle = 0, Depth = LootDepth.Surface, ChestChance = 0.2f };
		public override bool CarriesToAllies => true;   // carries buffs to allies
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 36;
		public override int PlaceholderIcon => ItemID.WispinaBottle;
		public override Color InkColor => new(150, 220, 255);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments | AugmentStat.Duration;   // Extend lengthens its life

		public const float Speed = 6f;

		/// <summary>Slow and steered, so each hit is worth more.</summary>
		public const float WispDamage = 1.3f;


		public override void Cast(SpellCast cast) {
			cast.DamageScale *= WispDamage;
			var player = cast.Caster;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			SpellBolt.Fire<WispOrb>(cast, player.Center, dir * Speed);
		}
	}
}
