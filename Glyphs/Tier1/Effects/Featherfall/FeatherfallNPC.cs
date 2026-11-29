using ArcaneSyntax.Core.Net;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier1.Effects.Featherfall
{
	/// <summary>
	/// Slow fall of a creature from Featherfall: fall speed is capped while the timer runs.
	/// Synced to every client (SpellNet).
	/// </summary>
	public class FeatherfallNPC : GlobalNPC
	{
		public const float MaxFallSpeed = 1.5f;

		int timeLeft;

		public override bool InstancePerEntity => true;

		public override void Load() => SpellNet.Register(nameof(FeatherfallNPC), r => {
			var npc = r.ReadNpc();
			int ticks = r.ReadInt32();
			if (npc != null)
				Start(npc, ticks);
		});

		public static void Start(NPC npc, int ticks) {
			SpellNet.Send(nameof(FeatherfallNPC), w => {
				w.WriteNpc(npc);
				w.Write(ticks);
			});
			var f = npc.GetGlobalNPC<FeatherfallNPC>();
			f.timeLeft = System.Math.Max(f.timeLeft, ticks);
		}

		public override void PostAI(NPC npc) {
			if (timeLeft <= 0)
				return;
			timeLeft--;
			if (npc.noGravity)
				return;
			if (npc.velocity.Y > MaxFallSpeed)
				npc.velocity.Y = MaxFallSpeed;
			if (Main.rand.NextBool(8)) {
				var d = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Cloud, 0f, 0f, 150, default, 0.8f);
				d.velocity = new Vector2(0f, -0.5f);
				d.noGravity = true;
			}
		}
	}
}
