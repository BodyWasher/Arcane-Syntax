using ArcaneSyntax.Core.Net;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Barrier
{
	/// <summary>The Barrier shield on a player: a hit no bigger than the shield is eaten whole, a bigger one is reduced and pops it.
	/// Drawn as a pearl bubble with ripples and cracks.</summary>
	public class BarrierPlayer : ModPlayer
	{
		public const int MaxShield = 50;
		const int RippleTicks = 14;
		const int FadeTicks = 30;

		public int Shield { get; private set; }
		int timeLeft;
		int ripple;          // ticks of ripple left
		int rippleDir = 1;   // side the hit came from
		int pulse;           // refill flash
		int fade;            // fade-out at the end

		// recent dome positions (every 2 ticks) for afterimages; allocated in Initialize, a field initializer would be shared
		Vector2[] trail;
		int trailClock;
		const int TrailLen = 7;

		public override void Initialize() => trail = new Vector2[TrailLen];

		enum Event : byte { Give, Hit, Break }

		public override void Load() => SpellNet.Register(nameof(BarrierPlayer), r => {
			int who = r.ReadByte();
			var evt = (Event)r.ReadByte();
			int shield = r.ReadInt16(), ticks = r.ReadInt32(), dir = r.ReadSByte();
			if (who >= Main.maxPlayers || !Main.player[who].active)
				return;
			var b = Main.player[who].GetModPlayer<BarrierPlayer>();
			switch (evt) {
				case Event.Give: b.Give(ticks); break;
				case Event.Hit: b.Hit(dir); break;
				case Event.Break: b.Break(); break;
			}
			b.Shield = shield;
			b.timeLeft = ticks;
			b.Sync(evt, dir);   // the server forwards it
		});

		/// <summary>The owner tells everyone what the shield did (others draw it).</summary>
		void Sync(Event evt, int dir = 0) {
			if (Player.whoAmI != Main.myPlayer && !SpellNet.Receiving)
				return;
			SpellNet.Send(nameof(BarrierPlayer), w => {
				w.Write((byte)Player.whoAmI);
				w.Write((byte)evt);
				w.Write((short)Shield);
				w.Write(timeLeft);
				w.Write((sbyte)dir);
			});
		}

		public bool Active => Shield > 0 && timeLeft > 0;

		public void Give(int ticks) {
			using var synced = FxMirror.Pause();   // every client runs Give itself
			bool was = Active;
			Shield = MaxShield;
			timeLeft = System.Math.Max(timeLeft, ticks);
			pulse = 16;
			fade = 0;
			SoundEngine.PlaySound((was ? SoundID.Item29 : SoundID.Item4) with { Pitch = 0.3f, Volume = 0.6f }, Player.Center);
			if (!SpellNet.Receiving)
				Sync(Event.Give);
		}

		public override void PostUpdate() {
			if (ripple > 0)
				ripple--;
			if (pulse > 0)
				pulse--;
			if (fade > 0)
				fade--;
			if (timeLeft > 0 && --timeLeft == 0 && Shield > 0) {
				Shield = 0;
				fade = FadeTicks;
			}
			if (Active)
				Lighting.AddLight(Player.Center, 0.35f, 0.32f, 0.45f);
			if (++trailClock % 2 == 0) {
				for (int i = TrailLen - 1; i > 0; i--)
					trail[i] = trail[i - 1];
				trail[0] = Player.MountedCenter;
			}
		}

		/// <summary>A hit no bigger than the shield is eaten whole.</summary>
		public override bool FreeDodge(Player.HurtInfo info) {
			if (Player.whoAmI != Main.myPlayer)
				return Active && info.Damage <= Shield;   // the owner's message brings the ripple and the new shield
			if (!Active || info.Damage > Shield)
				return false;
			Shield -= info.Damage;
			Hit(info.HitDirection);
			Player.SetImmuneTimeForAllTypes(Player.longInvince ? 60 : 30);
			if (Shield <= 0)
				Break();
			Sync(Shield <= 0 ? Event.Break : Event.Hit, info.HitDirection);
			return true;
		}

		/// <summary>A bigger hit is reduced by the shield, which then pops.</summary>
		public override void ModifyHurt(ref Player.HurtModifiers modifiers) {
			if (!Active || Player.whoAmI != Main.myPlayer)
				return;
			modifiers.ModifyHurtInfo += (ref Player.HurtInfo info) => {
				if (!Active || info.Damage <= Shield)
					return;
				info.Damage -= Shield;
				Shield = 0;
				Hit(info.HitDirection);
				Break();
				Sync(Event.Break, info.HitDirection);
			};
		}

		void Hit(int dir) {
			using var synced = FxMirror.Pause();
			ripple = RippleTicks;
			rippleDir = dir == 0 ? 1 : -dir;   // HitDirection is where the player flies; the hit came from the other side
			SoundEngine.PlaySound(SoundID.Item27 with { Pitch = 0.6f, Volume = 0.5f, MaxInstances = 3 }, Player.Center);
		}

		void Break() {
			timeLeft = 0;
			fade = 0;
			SoundEngine.PlaySound(SoundID.Shatter with { Volume = 0.8f }, Player.Center);
			for (int i = 0; i < 34; i++) {
				var dir = Main.rand.NextVector2Unit();
				Core.Visuals.InkSparks.Spawn(Player.Center + dir * Radius, dir * Main.rand.NextFloat(2f, 6f), PearlInk.At(i / 34f), 1.4f, Core.Visuals.InkSparks.Motion.Float);
			}
		}

		float Radius => System.Math.Max(Player.width, Player.height) * 0.5f + 24f;

		/// <summary>The bubble (additive, after players).</summary>
		internal void Draw() {
			float alpha = Active ? 1f : fade / (float)FadeTicks;
			if (alpha <= 0f)
				return;
			var c = Player.MountedCenter + new Vector2(0f, Player.gfxOffY);
			float r = Radius;
			float t = PearlInk.Now(0.012f);
			float hp = Active ? Shield / (float)MaxShield : 0f;
			float flash = pulse / 16f;
			// afterimages: faint rim copies where the dome recently was (visible only while moving)
			for (int i = 1; i < TrailLen; i++) {
				var at = trail[i];
				if (at == Vector2.Zero || Vector2.Distance(at, c) < 6f)
					continue;
				float k = 1f - i / (float)TrailLen;
				SoftRing.Draw(at, PearlInk.At(t + i * 0.08f) * (0.14f * k * alpha), r * (0.96f + 0.04f * k));
			}
			// one rim with a soft haze inside (no second ring: it left a seam)
			SoftRing.Draw(c, Color.Lerp(PearlInk.At(t), Color.White, 0.35f) * ((0.5f + 0.45f * flash) * alpha), r);
			// pearl colors run along the rim and the whole pattern slowly rotates
			const int Beads = 40;
			for (int i = 0; i < Beads; i++) {
				float a = MathHelper.TwoPi * i / Beads;
				var col = PearlInk.At(i / (float)Beads * 2f + t * 3f);
				SoftGlow.Draw(c + a.ToRotationVector2() * r * 0.88f, col * (0.42f * alpha), r * 0.2f);
			}
			// inner edge ripples: a ring of beads at ~0.8 radius with two traveling waves
			const int Inner = 48;
			float time = (float)Main.timeForVisualEffects;
			for (int i = 0; i < Inner; i++) {
				float a = MathHelper.TwoPi * i / Inner;
				float wob = 0.78f + 0.04f * System.MathF.Sin(a * 5f + time * 0.07f) + 0.025f * System.MathF.Sin(a * 3f - time * 0.05f);
				SoftGlow.Draw(c + a.ToRotationVector2() * r * wob, PearlInk.At(i / (float)Inner * 3f - t * 2f) * (0.2f * alpha), r * 0.13f);
			}
			// highlight at the top-left
			SoftGlow.Draw(c + new Vector2(-r * 0.45f, -r * 0.5f), Color.White * (0.35f * alpha), r * 0.22f);
			// sweeping shine every ~2.5 s along the diagonal; its length is the circle chord so it stays inside
			const int ShinePeriod = 150, ShineTicks = 18;
			int s = (int)(Main.timeForVisualEffects % ShinePeriod);
			if (s < ShineTicks) {
				float p = s / (float)ShineTicks;
				float off = MathHelper.Lerp(-r * 0.95f, r * 0.95f, p);
				float chord = 2f * System.MathF.Sqrt(System.Math.Max(0f, r * r * 0.86f - off * off));
				const float Diagonal = -MathHelper.PiOver4;   // the streak runs from top-left to bottom-right
				var across = (Diagonal + MathHelper.PiOver2).ToRotationVector2();
				var along = Diagonal.ToRotationVector2();
				var mid = c + across * off;
				float shine = System.MathF.Sin(p * MathHelper.Pi) * 0.45f * alpha;
				PearlInk.Streak(mid - along * chord / 2f, Diagonal, chord, r * 0.55f, Color.White * shine);
				PearlInk.Streak(mid - along * chord / 2f, Diagonal, chord, r * 0.16f, Color.White * (shine * 0.9f));
			}
			// cracks: more as the shield drains; fixed angles
			int cracks = (int)System.Math.Ceiling((1f - hp) * 7f);
			for (int i = 0; i < cracks && Active; i++) {
				float a = i * 2.39996f + 0.7f;   // golden angle spreads the cracks evenly
				var rim = c + a.ToRotationVector2() * r * 0.92f;
				float bend = a + MathHelper.Pi + (i % 2 == 0 ? 0.5f : -0.5f);
				PearlInk.Streak(rim, a + MathHelper.Pi, r * 0.32f, 2.5f, Color.White * (0.55f * alpha));
				PearlInk.Streak(rim + (a + MathHelper.Pi).ToRotationVector2() * r * 0.3f, bend, r * 0.22f, 2f, Color.White * (0.45f * alpha));
			}
			// hit ripple: an expanding ring and a flash on the hit side
			if (ripple > 0) {
				float p = 1f - ripple / (float)RippleTicks;
				SoftRing.Draw(c, Color.White * ((1f - p) * 0.8f * alpha), r * (1f + 0.35f * p));
				SoftGlow.Draw(c + new Vector2(rippleDir * r * 0.85f, 0f), Color.White * ((1f - p) * 0.7f), r * 0.45f);
			}
		}
	}

	internal class BarrierDrawSystem : ModSystem
	{
		public override void Load() => On_Main.DrawPlayers_AfterProjectiles += DrawAfterPlayers;

		static void DrawAfterPlayers(On_Main.orig_DrawPlayers_AfterProjectiles orig, Main self) {
			orig(self);
			if (Main.gameMenu)
				return;
			var sb = Main.spriteBatch;
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.Camera.Sampler, DepthStencilState.None, Main.Camera.Rasterizer, null, Main.Camera.GameViewMatrix.TransformationMatrix);
			foreach (var p in Main.ActivePlayers)   // every player's bubble (the shield state is synced)
				if (!p.dead)
					p.GetModPlayer<BarrierPlayer>().Draw();
			sb.End();
		}
	}
}
