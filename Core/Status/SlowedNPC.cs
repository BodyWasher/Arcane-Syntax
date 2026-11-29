using ArcaneSyntax.Core.Net;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Status
{
	/// <summary>
	/// Shared creature slowdown for effects (Chill, Honey...): every tick rolls back part of the distance travelled.
	/// Velocity is left alone, so AI that accelerates from its current speed does not stall. Bosses are slowed half as
	/// much. Applied on every client (SpellNet).
	/// </summary>
	public class SlowedNPC : GlobalNPC
	{
		float factor;
		int timeLeft;
		Color tint;
		bool cosmetic;   // hit-stop hold: does not count as "held" for reactions

		public override bool InstancePerEntity => true;

		public override void Load() {
			SpellNet.Register(nameof(SlowedNPC), r => {
				var npc = r.ReadNpc();
				float slow = r.ReadSingle();
				int ticks = r.ReadInt32();
				var tint = r.ReadColor();
				if (npc != null)
					Apply(npc, slow, ticks, tint);
			});
			SpellNet.Register(nameof(Release), r => {
				var npc = r.ReadNpc();
				if (npc != null)
					Release(npc);
			});
		}

		/// <summary>Slow by the fraction <paramref name="slow"/> (0.4 = 40%) for <paramref name="ticks"/> ticks.</summary>
		/// <param name="cosmetic">Hit stop: holds but gives no reactions (Shatter).</param>
		public static void Apply(NPC npc, float slow, int ticks, Color tint, bool cosmetic = false) {
			if (!cosmetic)   // hit-stop holds stay local: they would freeze the fight for everyone
				SpellNet.Send(nameof(SlowedNPC), w => {
					w.WriteNpc(npc);
					w.Write(slow);
					w.Write(ticks);
					w.WriteColor(tint);
				});
			Local(npc, slow, ticks, tint, cosmetic);
		}

		/// <summary>Like <see cref="Apply"/> but on this side only (callers that sync themselves).</summary>
		public static void Local(NPC npc, float slow, int ticks, Color tint, bool cosmetic = false) {
			var s = npc.GetGlobalNPC<SlowedNPC>();
			if (npc.boss)
				slow *= 0.5f;
			slow = MathHelper.Clamp(slow, 0f, 1f);
			if (s.timeLeft <= 0 || slow > s.factor + 0.001f) {
				s.factor = slow;   // 1 = Snare: stands still
				s.tint = tint;
				s.cosmetic = cosmetic;
				s.timeLeft = ticks;
			}
			else if (System.Math.Abs(slow - s.factor) <= 0.001f) {
				if (!cosmetic || s.cosmetic) {
					s.tint = tint;
					s.cosmetic = cosmetic;
				}
				s.timeLeft = System.Math.Max(s.timeLeft, ticks);
			}
		}

		/// <summary>The creature stands still (Snare, Freeze): slowdown 100% and not over yet.</summary>
		public static bool IsHeld(NPC npc) {
			var s = npc.GetGlobalNPC<SlowedNPC>();
			return s.timeLeft > 0 && s.factor >= 0.99f && !s.cosmetic;
		}

		/// <summary>Remove the hold and the slowdown (the Shatter reaction).</summary>
		public static void Release(NPC npc) {
			SpellNet.Send(nameof(Release), w => w.WriteNpc(npc));
			var s = npc.GetGlobalNPC<SlowedNPC>();
			s.timeLeft = 0;
			s.factor = 0f;
		}

		public override void PostAI(NPC npc) {
			if (timeLeft <= 0)
				return;
			timeLeft--;
			npc.position -= npc.velocity * factor;
		}

		public override void DrawEffects(NPC npc, ref Color drawColor) {
			if (timeLeft > 0)
				drawColor = Color.Lerp(drawColor, tint.MultiplyRGB(drawColor), 0.6f);
		}
	}
}
