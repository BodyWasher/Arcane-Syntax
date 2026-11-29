using System.Collections.Generic;
using ArcaneSyntax.Core.Net;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Status
{
	/// <summary>
	/// Debuffs scale with book power: the effect applies the vanilla debuff (its look, side effects and base damage
	/// stay) and this adds damage on top: the debuff's base damage x (book power - 1). The Novice book (x1) is pure
	/// vanilla, the Mage book (x4) four times. The extra damage lasts while the vanilla debuff is on the creature.
	/// Applied on every client (SpellNet).
	/// </summary>
	public class AfflictionNPC : GlobalNPC
	{
		/// <summary>Vanilla debuff damage to creatures, HP per second (approximated from the vanilla code).</summary>
		static readonly Dictionary<int, int> VanillaDps = new() {
			[BuffID.OnFire] = 4,
			[BuffID.OnFire3] = 15,
			[BuffID.Frostburn] = 8,
			[BuffID.Frostburn2] = 25,
			[BuffID.Poisoned] = 6,
			[BuffID.Venom] = 15,   // vanilla is about 30; growth with book power is halved (else 120 per second on the Mage book)
			[BuffID.CursedInferno] = 24,
			[BuffID.ShadowFlame] = 15,
		};

		// debuff -> extra damage per second; created in Apply (a shared field initializer would be one for all
		// creatures)
		Dictionary<int, int> extra;

		// Accelerate: all damage over time on the creature runs tempo times faster until tempoTicks ends
		int tempo = 1;
		int tempoTicks;

		public override bool InstancePerEntity => true;

		public override void Load() => SpellNet.Register(nameof(AfflictionNPC), r => {
			var npc = r.ReadNpc();
			int buff = r.ReadInt32(), ticks = r.ReadInt32();
			float power = r.ReadSingle();
			int tempo = r.ReadByte();
			if (npc != null)
				Apply(npc, buff, ticks, power, tempo);
		});

		/// <summary>
		/// Apply the vanilla debuff and the extra damage by book power (<paramref name="bookPower"/> already includes
		/// Amplify). <paramref name="tempo"/> is Accelerate: damage over time runs that many times faster; the effect
		/// already divided the duration, so the total damage is the same.
		/// </summary>
		public static void Apply(NPC npc, int buffType, int ticks, float bookPower, int tempo = 1) {
			SpellNet.Send(nameof(AfflictionNPC), w => {
				w.WriteNpc(npc);
				w.Write(buffType);
				w.Write(ticks);
				w.Write(bookPower);
				w.Write((byte)tempo);
			});
			npc.AddBuff(buffType, ticks, quiet: SpellNet.Receiving);
			if (tempo > 1) {
				var t = npc.GetGlobalNPC<AfflictionNPC>();
				if (tempo >= t.tempo || t.tempoTicks <= 0) {
					t.tempo = tempo;
					t.tempoTicks = System.Math.Max(t.tempoTicks, ticks);
				}
			}
			if (bookPower <= 1f || !VanillaDps.TryGetValue(buffType, out int dps))
				return;
			var a = npc.GetGlobalNPC<AfflictionNPC>();
			a.extra ??= new Dictionary<int, int>();
			int add = (int)(dps * (bookPower - 1f));
			if (!a.extra.TryGetValue(buffType, out int old) || add > old)
				a.extra[buffType] = add;
		}

		public override void PostAI(NPC npc) {
			if (tempoTicks > 0 && --tempoTicks == 0)
				tempo = 1;
		}

		public override void UpdateLifeRegen(NPC npc, ref int damage) {
			AddExtra(npc, ref damage);
			// tempo speeds up HP loss but not the size of one damage number (damage): numbers then appear more often,
			// not bigger
			if (tempo > 1 && tempoTicks > 0 && npc.lifeRegen < 0)
				npc.lifeRegen *= tempo;
		}

		void AddExtra(NPC npc, ref int damage) {
			if (extra == null || extra.Count == 0)
				return;
			List<int> gone = null;
			foreach (var (buff, add) in extra) {
				if (!npc.HasBuff(buff)) {
					(gone ??= new List<int>()).Add(buff);
					continue;
				}
				if (npc.lifeRegen > 0)
					npc.lifeRegen = 0;
				npc.lifeRegen -= add * 2;   // lifeRegen is in half HP per second
				if (damage < add / 4 + 1)
					damage = add / 4 + 1;
			}
			if (gone != null)
				foreach (int b in gone)
					extra.Remove(b);
		}
	}
}
