using ArcaneSyntax.Core.Net;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Status
{
	/// <summary>
	/// Bleeding: its own wound with damage over time (the vanilla Blood Butchered debuff deals none). The effect sets
	/// the damage per second (grows with book power); a new wound is never weaker than the old one and extends it.
	/// Applied on every client (SpellNet).
	/// </summary>
	public class BleedingNPC : GlobalNPC
	{
		int damagePerSecond;
		int timeLeft;
		int tempo = 1;   // Accelerate: HP drain is tempo times faster, damage numbers keep their size but come more often

		public override bool InstancePerEntity => true;

		public bool Active => timeLeft > 0;

		public override void Load() => SpellNet.Register(nameof(BleedingNPC), r => {
			var npc = r.ReadNpc();
			int dps = r.ReadInt32(), ticks = r.ReadInt32(), tempo = r.ReadByte();
			if (npc != null)
				Apply(npc, dps, ticks, tempo);
		});

		public static void Apply(NPC npc, int damagePerSecond, int ticks, int tempo = 1) {
			SpellNet.Send(nameof(BleedingNPC), w => {
				w.WriteNpc(npc);
				w.Write(damagePerSecond);
				w.Write(ticks);
				w.Write((byte)System.Math.Clamp(tempo, 1, 255));
			});
			var b = npc.GetGlobalNPC<BleedingNPC>();
			if (damagePerSecond * tempo >= b.damagePerSecond * b.tempo || b.timeLeft <= 0) {
				b.damagePerSecond = damagePerSecond;
				b.tempo = System.Math.Max(1, tempo);
			}
			b.timeLeft = System.Math.Max(b.timeLeft, ticks);
		}

		public static bool IsBleeding(NPC npc) => npc.GetGlobalNPC<BleedingNPC>().Active;

		public override void PostAI(NPC npc) {
			if (timeLeft > 0)
				timeLeft--;
		}

		public override void UpdateLifeRegen(NPC npc, ref int damage) {
			if (timeLeft <= 0 || damagePerSecond <= 0)
				return;
			if (npc.lifeRegen > 0)
				npc.lifeRegen = 0;
			npc.lifeRegen -= damagePerSecond * tempo * 2;   // lifeRegen is in half HP per second
			if (damage < damagePerSecond / 4 + 1)
				damage = damagePerSecond / 4 + 1;   // number overhead: damage about every quarter second
		}

		public override void DrawEffects(NPC npc, ref Color drawColor) {
			if (timeLeft > 0 && Main.rand.NextBool(4)) {
				var d = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Blood, 0f, 1.5f, 0, default, 1.1f);
				d.noGravity = false;
			}
		}
	}
}
