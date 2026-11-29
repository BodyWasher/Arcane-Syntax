using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Status
{
	/// <summary>
	/// Healing pool for spells (Vampirism, Siphon): its own, separate from and smaller than vanilla <see
	/// cref="Player.lifeSteal"/>: up to <see cref="Max"/> HP, regenerating <see cref="RegenPerSecond"/> HP per second.
	/// Vanilla gives up to 80 HP and about 36 HP/s, so one hit for thousands drained it at once. Also at most once per
	/// <see cref="Cooldown"/> ticks: frequent forms (Orbital Strike pulses 12 times a second, Stream) would otherwise
	/// heal on every hit.
	/// </summary>
	public class SpellLeech : ModPlayer
	{
		public const float Max = 30f;
		public const float RegenPerSecond = 12f;
		public const int Cooldown = 12;

		float pool = Max;
		uint lastHeal;

		/// <summary>Take up to <paramref name="want"/> HP from the pool; returns how much was given.</summary>
		public static int Take(Player player, int want) {
			var l = player.GetModPlayer<SpellLeech>();
			if (Main.GameUpdateCount - l.lastHeal < Cooldown)
				return 0;
			int got = System.Math.Min(want, (int)l.pool);
			if (got > 0) {
				l.pool -= got;
				l.lastHeal = Main.GameUpdateCount;
			}
			return got;
		}

		public override void PostUpdate() {
			if (pool < Max)
				pool = System.Math.Min(Max, pool + RegenPerSecond / 60f);
		}
	}
}
