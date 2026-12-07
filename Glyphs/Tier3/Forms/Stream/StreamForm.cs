using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;

namespace ArcaneSyntax.Glyphs.Tier3.Forms.Stream
{
	/// <summary>
	/// Continuous stream of drops (like Golden Shower / Cursed Flames): they arc under gravity and pierce one target by themselves.
	/// Casts very fast and pays in damage: each drop deals 55%.
	/// </summary>
	public class StreamForm : FormGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 2;
		public override bool CarriesToAllies => true;   // buff on a friend
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 8;
		public override int ScrollBurst => 60;   // a scroll fires one second of stream
		public override int PlaceholderIcon => ItemID.GoldenShower;
		public override Color InkColor => new(255, 210, 60);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments;

		public const float Speed = 10f;

		/// <summary>Damage of each drop (the price of speed).</summary>
		public const float DropDamage = 0.55f;

		public const string EssenceGroup = "ArcaneSyntax:StreamEssence";

		public override void AddRecipeGroups() =>
			RecipeGroup.RegisterGroup(EssenceGroup, new RecipeGroup(
				() => Language.GetTextValue("Mods.ArcaneSyntax.RecipeGroups.IchorOrCursedFlame"), ItemID.Ichor, ItemID.CursedFlame));

		public override void Essence(Recipe recipe) => recipe.AddRecipeGroup(EssenceGroup, 10);

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var dir = (cast.Aim - player.Center).SafeNormalize(Vector2.UnitX * player.direction);
			cast.DamageScale *= DropDamage;
			cast.DigChance *= DropDamage;   // a rapid form digs by area: one pickaxe hit per block with its per-hit share
			SpellBolt.Fire<StreamDrop>(cast, player.Center, dir.RotatedByRandom(0.04f) * Speed);
			SoundEngine.PlaySound(SoundID.Item13 with { Volume = 0.4f, MaxInstances = 3 }, player.Center);
		}
	}
}
