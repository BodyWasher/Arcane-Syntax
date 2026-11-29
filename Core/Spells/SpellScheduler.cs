using System;
using System.Collections.Generic;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Spells
{
	/// <summary>
	/// Delayed parts of spells (Delay): "do this in N ticks". Caster client only; the queue is cleared on leaving the world.
	/// </summary>
	public class SpellScheduler : ModSystem
	{
		static readonly List<(int Tick, Action Run)> pending = new();
		static int now;

		public static void After(int ticks, Action run) => pending.Add((now + Math.Max(1, ticks), run));

		public override void PostUpdateEverything() {
			now++;
			for (int i = 0; i < pending.Count; i++) {
				if (pending[i].Tick > now)
					continue;
				var run = pending[i].Run;
				pending.RemoveAt(i--);
				run();   // may queue new delayed parts: they go to the end of the list
			}
		}

		public override void OnWorldUnload() => pending.Clear();

		public override void Unload() => pending.Clear();
	}
}
