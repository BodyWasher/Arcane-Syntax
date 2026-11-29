using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Swap
{
	/// <summary>Swap: you and a creature trade places, feet to feet. Not bosses or worms; if either would be stuck at the new spot, it fizzles. Once per cast.
	/// Visuals: <see cref="SwapRibbon"/>.</summary>
	public class SwapEffect : EffectGlyph
	{
		public override int Tier => 5;
		public override int ManaCost => 6;
		public override int CastWeight => 2;
		public override SpellTarget Targets => SpellTarget.Creature;
		public override int PlaceholderIcon => ItemID.TeleportationPotion;
		public override Color InkColor => new(235, 210, 255);
		public override InkStyle InkStyle => InkStyle.Arcane;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.TeleportationPotion, 5);
			recipe.AddIngredient(ItemID.LunarBar, 3);
		}

		static bool IsWorm(NPC npc) => npc.realLife >= 0 || npc.aiStyle == NPCAIStyleID.Worm;

		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) {
			var player = cast.Caster;
			if (player.whoAmI != Main.myPlayer || !cast.FirstTime(this))
				return;
			if (npc.boss || IsWorm(npc) || player.mount.Active) {
				cast.Fizzle(this, npc.Center);
				return;
			}
			var playerTo = new Vector2(npc.Center.X - player.width / 2f, npc.Bottom.Y - player.height);
			var npcTo = new Vector2(player.Center.X - npc.width / 2f, player.Bottom.Y - npc.height);
			if (Collision.SolidCollision(playerTo, player.width, player.height) || !npc.noTileCollide && Collision.SolidCollision(npcTo, npc.width, npc.height)) {
				cast.Fizzle(this, npc.Center);
				return;
			}
			var a = player.Center;
			var b = npc.Center;
			player.Teleport(playerTo, -1);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, player.whoAmI, playerTo.X, playerTo.Y, -1);
			player.velocity = Vector2.Zero;
			player.fallStart = (int)(player.position.Y / 16f);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.PlayerControls, -1, -1, null, player.whoAmI);   // stopped: others otherwise kept the old running speed for a moment
			Core.Net.NpcSync.Place(npc, npcTo);
			SwapRibbon.Spawn(cast, a, b, player.Size, npc.Size);
			SoundEngine.PlaySound(SoundID.Item8 with { Pitch = 0.2f, Volume = 0.8f }, a);
			SoundEngine.PlaySound(SoundID.Item6 with { Pitch = 0.5f, Volume = 0.5f }, b);
		}
	}
}
