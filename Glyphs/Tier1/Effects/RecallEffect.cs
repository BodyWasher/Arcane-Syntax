using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Effects
{
	/// <summary>
	/// Recall: home, like a Magic Mirror. Cast at home (within <see cref="HomeTiles"/> of your spawn) while your Beacon stands, it
	/// takes you to the Beacon instead, like the way back of a Potion of Return; the Beacon is used up. Self only. Craft: 3 recall potions.
	/// </summary>
	public class RecallEffect : EffectGlyph
	{
		public override int ManaCost => 10;
		public override SpellTarget Targets => SpellTarget.Self;
		public override int PlaceholderIcon => ItemID.RecallPotion;   // icon is the potion itself
		public override bool IsPotion => true;   // a vanilla potion icon: listed with the potions
		public override Color InkColor => new(150, 200, 255);
		public override InkStyle InkStyle => InkStyle.Wind;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.RecallPotion, 3);

		/// <summary>How close to the spawn point (bed or world spawn) counts as home.</summary>
		public const int HomeTiles = 50;

		/// <summary>The player's spawn: a valid bed, else the world spawn (world coordinates, at the feet).</summary>
		static Vector2 Home(Player p) => p.SpawnX >= 0 && p.SpawnY >= 0 && Player.CheckSpawn(p.SpawnX, p.SpawnY)
			? new Vector2(p.SpawnX, p.SpawnY).ToWorldCoordinates()
			: new Vector2(Main.spawnTileX, Main.spawnTileY).ToWorldCoordinates();

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI != Main.myPlayer)
				return;
			Sparkle(target);
			// pixels scatter where the caster left and gather where they arrive
			Core.Visuals.InkPixels.Burst(target.Center, 60, 7f, InkStyle, InkColor, life: 34);
			target.RemoveAllGrapplingHooks();
			var beacon = target.GetModPlayer<Tier2.Effects.Beacon.BeaconPlayer>();
			if (Vector2.Distance(target.Bottom, Home(target)) < HomeTiles * 16f && beacon.Spot() is Vector2 pos) {
				target.Teleport(pos, TeleportationStyleID.RecallPotion);
				beacon.Portal = null;   // one use, like after a death
				if (Main.netMode == NetmodeID.MultiplayerClient)
					NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, target.whoAmI, pos.X, pos.Y, TeleportationStyleID.RecallPotion);
			}
			else
				target.Spawn(PlayerSpawnContext.RecallFromItem);
			Core.Visuals.InkPixels.Gather(target.Center, 70f, 60, 16, InkStyle, InkColor);
			Sparkle(target);
		}

		static void Sparkle(Player p) {
			for (int i = 0; i < 30; i++)
				Dust.NewDust(p.position, p.width, p.height, DustID.MagicMirror, 0f, 0f, 150, default, 1.1f);
		}
	}
}
