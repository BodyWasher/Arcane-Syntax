using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects
{
	/// <summary>
	/// Teleport to the hit point (like the Rod of Discord); tries one tile higher if cramped, otherwise fails.
	/// Once per spell, weighs as 3 glyphs.
	/// </summary>
	public class BlinkEffect : EffectGlyph
	{
		public override int Tier => 3;
		public override int ManaCost => 30;   // high price: no teleport spam
		public override SpellTarget Targets => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int PlaceholderIcon => ItemID.RodofDiscord;
		public override Color InkColor => new(200, 120, 255);
		public override InkStyle InkStyle => InkStyle.Shadow;
		public override int CastWeight => 3;
		public override string OncePerSpell => "Blink";

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.CrystalShard, 10);
			recipe.AddIngredient(ItemID.TeleportationPotion);
			recipe.AddIngredient(ItemID.SoulofMight, 3);
			recipe.AddIngredient(ItemID.SoulofSight, 3);
			recipe.AddIngredient(ItemID.SoulofFright, 3);
		}

		// Once per cast: with Split, Lightning or area only the first hit teleports.
		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) {
			if (cast.FirstTime(this))
				Blink(cast.Caster, npc.Top - new Vector2(0f, 24f));
		}

		public override void OnTile(SpellCast cast, Point tile, GlyphStats stats) {
			if (cast.FirstTime(this))
				Blink(cast.Caster, tile.ToWorldCoordinates(8f, -24f));
		}

		public override void OnPoint(SpellCast cast, Vector2 world, GlyphStats stats) {
			if (cast.FirstTime(this))
				Blink(cast.Caster, world);
		}

		void Blink(Player player, Vector2 center) {
			if (player.whoAmI != Main.myPlayer)
				return;
			for (int up = 0; up < 4; up++) {
				var pos = center - player.Size / 2f - new Vector2(0f, 16f * up);
				if (Collision.SolidCollision(pos, player.width, player.height))
					continue;
				// pixels scatter where the caster left and gather where they arrive
				Core.Visuals.InkPixels.Burst(player.Center, 60, 7f, InkStyle, InkColor, life: 34);
				player.Teleport(pos, TeleportationStyleID.RodOfDiscord);
				Core.Visuals.InkPixels.Gather(pos + player.Size / 2f, 70f, 60, 16, InkStyle, InkColor);
				if (Main.netMode == NetmodeID.MultiplayerClient)
					NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, player.whoAmI, pos.X, pos.Y, TeleportationStyleID.RodOfDiscord);
				return;
			}
			for (int i = 0; i < 8; i++)
				Dust.NewDust(center - new Vector2(8f), 16, 16, DustID.PurpleTorch);
		}
	}
}
