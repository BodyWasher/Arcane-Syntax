using ArcaneSyntax.Core.Net;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Pull
{
	/// <summary>Pull hook: carries the player to a point along a sineOut curve (sharp start, soft end) until arrival, a wall, or <see cref="MaxTicks"/>.
	/// No fall damage afterwards. Own player only (a client sets its own velocity).</summary>
	public class PullPlayer : ModPlayer
	{
		/// <summary>At most a second: Projectile flies 120 tiles, but the hook is not a teleport.</summary>
		public const int MaxTicks = 60;

		Vector2 path;
		int t, ticks;
		Vector2 lastPosition;
		Color ink;

		/// <summary>Pull toward <paramref name="to"/>; <paramref name="speed"/> is the average speed in px/tick (sets the duration).</summary>
		public override void Load() => SpellNet.Register(nameof(PullPlayer), r => {
			int who = r.ReadByte();
			var to = r.ReadVector();
			float speed = r.ReadSingle();
			var ink = r.ReadColor();
			if (who < Main.maxPlayers && Main.player[who].active)
				Start(Main.player[who], to, speed, ink);
		});

		public static void Start(Player player, Vector2 to, float speed, Color ink) {
			SpellNet.Send(nameof(PullPlayer), w => {
				w.Write((byte)player.whoAmI);
				w.WriteVector(to);
				w.Write(speed);
				w.WriteColor(ink);
			});
			var p = player.GetModPlayer<PullPlayer>();
			p.ink = ink;
			p.path = to - player.Center;
			p.ticks = (int)MathHelper.Clamp(p.path.Length() / speed, 6f, MaxTicks);
			p.t = 0;
			p.lastPosition = player.position;
		}

		public override void PreUpdateMovement() {
			if (ticks <= 0)
				return;
			if (Player.dead || Player.mount.Active || Player.grappling[0] >= 0) {
				ticks = 0;
				return;
			}
			var step = path * (Common.Shove.Ease((t + 1) / (float)ticks) - Common.Shove.Ease(t / (float)ticks));
			// blocked (barely moved though it should have) or arrived: release
			bool stuck = t > 2 && Vector2.Distance(Player.position, lastPosition) < step.Length() * 0.2f + 0.1f;
			if (stuck || ++t > ticks) {
				Player.fallStart = (int)(Player.position.Y / 16f);
				ticks = 0;
				return;
			}
			lastPosition = Player.position;
			Player.velocity = step;
			Player.fallStart = (int)(Player.position.Y / 16f);
			Core.Visuals.Booms.Trail(Player, ink);   // trail only while the hook carries
		}
	}
}
