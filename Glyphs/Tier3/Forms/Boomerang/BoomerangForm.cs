using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Forms.Boomerang
{
	/// <summary>
	/// Flies to the cursor and returns (like Light Disc / Bananarang); turns on the first hit and hits everything on the way back, so a target can be hit twice.
	/// Fast: 24 px/tick, ~28 tiles.
	/// </summary>
	public class BoomerangForm : FormGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 1;
		public override bool CarriesToAllies => true;   // buff on a friend
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 18;
		public override int PlaceholderIcon => ItemID.Bananarang;
		public override Color InkColor => new(255, 220, 90);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments;   // Homing works, so it is allowed

		/// <summary>Speed per step; the bolt makes 2 steps per tick, so 24 px/tick.</summary>
		public const float Speed = 12f;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.Bananarang);

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			SpellBolt.Fire<BoomerangBolt>(cast, player.Center, dir * Speed);
			SoundEngine.PlaySound(SoundID.Item1, player.Center);
		}
	}
}
