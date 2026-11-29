using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Common
{
	/// <summary>
	/// Base for potion glyphs (tier 3 by default): the vanilla potion buff on self for 60 s (+30 s per Extend). Mana 6 makes it a pre-fight setup;
	/// a spell may stack several. Essence is 3 of the potion, the icon is the potion. A subclass only sets the buff and the potion.
	/// </summary>
	public abstract class PotionBuffEffect : EffectGlyph
	{
		public override int Tier => 3;
		public override bool Shared => true;   // applies to the caster and to allies nearby
		public override int ManaCost => 6;
		public override SpellTarget Targets => SpellTarget.Self | SpellTarget.Ally;
		public override AugmentStat AcceptedAugments => AugmentStat.Duration | AugmentStat.Radius;
		public override int PlaceholderIcon => Potion;

		/// <summary>One potion buff per spell (any of them); Extend lengthens it.</summary>
		public override string OncePerSpell => "PotionBuff";

		/// <summary>Vanilla buff (BuffID).</summary>
		protected abstract int Buff { get; }

		/// <summary>Potion of this buff (ItemID): essence and placeholder icon.</summary>
		protected abstract int Potion { get; }

		public const int BaseSeconds = 60;
		public const int SecondsPerExtend = 30;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(Potion, 3);

		/// <summary>Buff on self directly; on another player through the vanilla net message (like a weapon buff).</summary>
		public static void GiveBuff(Player target, int buff, int ticks) {
			if (target.whoAmI == Main.myPlayer)
				target.AddBuff(buff, ticks);
			else if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.AddPlayerBuff, -1, -1, null, target.whoAmI, buff, ticks);
		}

		/// <summary>Radius: also players near the target (3 tiles, +2 per further Radius).</summary>
		public static void ToPlayersAround(Player target, GlyphStats stats, System.Action<Player> give) {
			if (stats.Radius <= 0)
				return;
			float range = 16f * (3f + 2f * (stats.Radius - 1));
			foreach (var p in Main.ActivePlayers)
				if (p != target && !p.dead && Vector2.Distance(p.Center, target.Center) <= range)
					give(p);
		}

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			int ticks = 60 * (BaseSeconds + SecondsPerExtend * stats.Duration);
			GiveBuff(target, Buff, ticks);
			ToPlayersAround(target, stats, p => GiveBuff(p, Buff, ticks));
			for (int i = 0; i < 10; i++) {
				Core.Visuals.InkSparks.SpawnIn(target.position, target.width, target.height, new Vector2(0f, -1.5f), InkColor, 1f, Core.Visuals.InkSparks.Motion.Float);
			}
		}
	}
}
