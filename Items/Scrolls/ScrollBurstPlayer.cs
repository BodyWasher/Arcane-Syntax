using ArcaneSyntax.Core.Spells;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArcaneSyntax.Items.Scrolls
{
	/// <summary>
	/// Burst of a scroll with a held form (<see cref="Core.Glyphs.FormGlyph.ScrollBurst"/>): the scroll makes the first
	/// cast itself, the rest happen here every <c>interval</c> ticks until the burst ends. Lives on the player, not the
	/// item: the last scroll of a stack vanishes at once, but the burst must finish. Each shot pays the scroll's mana;
	/// no mana, death or a stun ends the burst. Caster's client only (like the cast itself).
	/// </summary>
	public class ScrollBurstPlayer : ModPlayer
	{
		CompiledSpell spell;
		BookLimits limits;
		IEntitySource source;
		int mana, interval, left, next;

		public void Start(CompiledSpell s, BookLimits l, IEntitySource src, int manaPerShot, int every, int duration) {
			spell = s;
			limits = l;
			source = src;
			mana = manaPerShot;
			interval = System.Math.Max(1, every);
			left = duration - interval;
			next = interval;
		}

		public override void PostUpdate() {
			if (spell == null || Player.whoAmI != Main.myPlayer)
				return;
			if (Player.dead || Player.CCed || Player.noItems || left <= 0) {
				spell = null;
				return;
			}
			left--;
			if (--next > 0)
				return;
			next = interval;
			var cast = new SpellCast(Player, spell, limits, source, Main.MouseWorld);
			if (!spell.Form.CanCast(cast) || (mana > 0 && !Player.CheckMana(mana, pay: true))) {
				spell = null;
				return;
			}
			Player.manaRegenDelay = (int)Player.maxRegenDelay;
			Player.direction = Main.MouseWorld.X >= Player.Center.X ? 1 : -1;
			using (Core.Net.FxMirror.Record())
				spell.Form.Launch(cast);
		}
	}
}
