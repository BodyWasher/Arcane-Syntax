using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>Water: places water like a bucket (see <see cref="LiquidEffect"/>). Radius makes a square. Craft: water bucket.</summary>
	public class WaterEffect : LiquidEffect
	{
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.WaterBucket;
		public override Color InkColor => new(70, 130, 255);
		public override InkStyle InkStyle => InkStyle.Water;
		protected override int Liquid => LiquidID.Water;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.WaterBucket);

		/// <summary>Wetness duration on a creature or player (vanilla Wet debuff), in seconds.</summary>
		public const int WetSeconds = 10;

		/// <summary>On a creature: water in its cell and the Wet debuff.</summary>
		public override void OnNPC(SpellCast cast, NPC npc, GlyphStats stats) {
			base.OnNPC(cast, npc, stats);
			npc.AddBuff(BuffID.Wet, 60 * WetSeconds);
		}

		/// <summary>On a player: water in their cell and Wet (directly on self, by net message on another player).</summary>
		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			base.OnPlayer(cast, target, stats);
			if (target.whoAmI == Main.myPlayer)
				target.AddBuff(BuffID.Wet, 60 * WetSeconds);
			else if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.AddPlayerBuff, -1, -1, null, target.whoAmI, BuffID.Wet, 60 * WetSeconds);
		}
	}
}
