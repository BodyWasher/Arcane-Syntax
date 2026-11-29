using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Status
{
	/// <summary>
	/// Hit stop: for a few ticks the world freezes. Nearby creatures are held (<see cref="SlowedNPC"/>, bosses half as
	/// much) and hostile projectiles stand still; the player and own projectiles keep going (the strike itself must
	/// proceed). This client only.
	/// </summary>
	public class HitStop : GlobalProjectile
	{
		const float RangeTiles = 80f;

		static int left;
		static Vector2 center;

		public static void Freeze(Vector2 at, int ticks) {
			left = System.Math.Max(left, ticks);
			center = at;
			foreach (var npc in Main.ActiveNPCs)
				if (!npc.friendly && Vector2.Distance(npc.Center, at) < RangeTiles * 16f)
					SlowedNPC.Apply(npc, 1f, ticks, Color.White, cosmetic: true);   // not "held" for the Shatter reaction
		}

		public override void PostAI(Projectile projectile) {
			if (left > 0 && projectile.hostile && Vector2.Distance(projectile.Center, center) < RangeTiles * 16f)
				projectile.position -= projectile.velocity;
		}

		internal class Clock : ModSystem
		{
			public override void PostUpdateEverything() {
				if (left > 0)
					left--;
			}

			public override void OnWorldUnload() => left = 0;
		}
	}
}
