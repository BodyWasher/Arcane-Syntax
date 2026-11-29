using System.Collections.Generic;
using System.IO;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Forms.Singularity
{
	/// <summary>
	/// The Singularity sphere. Phases (ticks):
	/// <list type="number">
	/// <item><b>Grow</b> (<see cref="GrowTicks"/>): bounces up from a point in front of the book, follows the player, aims at the cursor.</item>
	/// <item><b>Flight</b> (12-40 depending on distance): to the cursor on sineOut, glowing trail, faint lens.</item>
	/// <item><b>Wait</b> (<see cref="WaitTicks"/>): hangs in place, pulsing.</item>
	/// <item><b>Expand</b> (<see cref="ExpandTicks"/>): swells <see cref="ExpandScale"/> times with a bounce.</item>
	/// <item><b>Suck</b> (at least <see cref="SuckTicks"/>, +30 per Extend): pulls enemies, hits every <see cref="PulseEvery"/>
	/// ticks, slowly shrinks to <see cref="ShrinkTo"/> of the flight size. Particles fade in across the zone (wider
	/// horizontally) and are drawn into the core with growing acceleration; in the last <see cref="Rush"/> ticks the
	/// remaining ones rush in, so all are swallowed by the time it has shrunk and the burst happens exactly then.</item>
	/// <item><b>Burst</b>: the whole chain at 100%, swallowed particles fly back out and fade; flash, shock wave.</item>
	/// </list>
	/// Everything is drawn the ordinary way, not through the pixel layer: that layer is built before camera shake and
	/// smoothing, so the core drifted from its glow. The lens is a screen shader (<see cref="Lenses"/>).
	/// ai[0] = Radius scale, ai[1] = 24-bit RGB colour, ai[2] = suck ticks. Target and flight start live in extra AI.
	/// </summary>
	public class SingularityOrb : ModProjectile
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.FallingStar}";   // never drawn

		public const int GrowTicks = 25, WaitTicks = 15, ExpandTicks = 14, SuckTicks = 60, AfterTicks = 40, PulseEvery = 10;
		const int SpawnWindow = 20;          // first suck ticks, while particles fade in
		const int Rush = 18;                 // last shrink ticks: remaining particles accelerate hard toward the core
		const float Radius0 = 13f;           // core radius in flight, px
		public const float ExpandScale = 4f, ShrinkTo = 0.85f;
		const float PullRadius = 300f;       // pull and damage zone (x(1 + 0.5 per Radius))
		const float BurstRadius = 190f;      // burst
		const float QuadK = 5f;              // core quad is this many times the disc: all the glow is drawn in it, no separate sprite
		const float BookDistance = 47f;      // from the player centre toward the cursor
		const int TrailLength = 18;

		static Asset<Effect> coreFx;
		static Asset<Texture2D> noise;

		SpellCast cast;
		Vector2 offset;      // Split offset from the cursor
		Vector2 start, target;
		int flyTicks = 24;
		int burstAge = -1;   // age at the burst (-1: not yet)
		int homingFoe = -1;  // Homing: the enemy it flies to (owner only)
		const float HomingReach = 320f;
		bool launched;
		float seed;
		List<Vector2> trail;
		List<Mote> motes;
		List<Color> swallowed;   // colours of swallowed particles; they fly back out on the burst

		float Scale => System.Math.Max(1f, Projectile.ai[0]);
		int Suck => (int)Projectile.ai[2];
		int Age => (int)Projectile.localAI[0];
		float Pull => PullRadius * (1f + 2f * (Scale - 1f));   // Scale = 1 + 0.25 per Radius, so the zone grows 50% per Radius

		int FlyStart => GrowTicks;
		int WaitStart => GrowTicks + flyTicks;
		int ExpandStart => WaitStart + WaitTicks;
		int SuckStart => ExpandStart + ExpandTicks;
		bool Burst => burstAge >= 0;
		bool Sucking => Age >= SuckStart && !Burst;

		Color Ink {
			get {
				int rgb = (int)Projectile.ai[1];
				return new Color((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
			}
		}

		public static void Spawn(SpellCast cast, Vector2 offset, GlyphStats stats) {
			var ink = cast.Spell.Ink;
			float scale = 1f + 0.25f * stats.Radius;
			int suck = SuckTicks + 30 * stats.Duration;
			int id = Projectile.NewProjectile(cast.Source, BookPoint(cast.Caster, cast.Aim), Vector2.Zero, ModContent.ProjectileType<SingularityOrb>(), 0, 0f,
				cast.Caster.whoAmI, scale, (ink.R << 16) | (ink.G << 8) | ink.B, suck);
			if (Main.projectile[id].ModProjectile is SingularityOrb s) {
				s.cast = cast.Fork();
				s.offset = offset;
				s.target = cast.Aim + offset;
				Core.Net.SpellNet.SyncProjectile(s.Projectile);
			}
			SoundEngine.PlaySound(SoundID.Item8 with { Pitch = -0.6f, Volume = 0.7f }, cast.Caster.Center);
		}

		/// <summary>Point in front of the book, from the player centre toward the cursor.</summary>
		static Vector2 BookPoint(Player p, Vector2 aim) => p.MountedCenter + (aim - p.MountedCenter).SafeNormalize(Vector2.UnitX * p.direction) * BookDistance;

		public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1400;

		public override void SetDefaults() {
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 2;
		}

		public override bool ShouldUpdatePosition() => false;

		public override void SendExtraAI(BinaryWriter writer) {
			writer.WriteVector2(start);
			writer.WriteVector2(target);
			writer.Write((short)flyTicks);
			writer.Write(launched);
		}

		public override void ReceiveExtraAI(BinaryReader reader) {
			start = reader.ReadVector2();
			target = reader.ReadVector2();
			flyTicks = reader.ReadInt16();
			launched = reader.ReadBoolean();
		}

		/// <summary>Suck-pulse strength: 1 at the hit, fading smoothly. Drives the lens and core glow; a refraction ring per hit drew a sharp warm circle around the sphere.</summary>
		float PulseGlow {
			get {
				if (!Sucking)
					return 0f;
				int since = (Age - SuckStart) % PulseEvery - (PulseEvery - 1);
				if (since < 0)
					since += PulseEvery;
				return System.MathF.Exp(-since * 0.35f);
			}
		}

		/// <summary>Current core radius in px.</summary>
		float CoreRadius {
			get {
				int age = Age;
				float r0 = Radius0 * Scale;
				if (Burst)
					return r0 * ShrinkTo * System.Math.Max(0f, 1f - (age - burstAge) / 4f);
				if (age < GrowTicks)
					return r0 * Bounce(age / (float)GrowTicks);
				if (age < ExpandStart)
					return r0 * (1f + 0.06f * System.MathF.Sin(age * 0.5f));
				if (age < SuckStart)
					return r0 * MathHelper.Lerp(1f, ExpandScale, Bounce((age - ExpandStart) / (float)ExpandTicks));
				float t = MathHelper.Clamp((age - SuckStart) / (float)System.Math.Max(1, Suck), 0f, 1f);
				return r0 * MathHelper.Lerp(ExpandScale, ShrinkTo, Easing.Get("sineIn", t));
			}
		}

		/// <summary>Growth with a bounce: overshoots 1 and settles back.</summary>
		static float Bounce(float t) {
			t = MathHelper.Clamp(t, 0f, 1f);
			return 1f - System.MathF.Exp(-6f * t) * System.MathF.Cos(t * 9.5f);
		}

		public override void AI() {
			trail ??= new List<Vector2>();
			motes ??= new List<Mote>();
			swallowed ??= new List<Color>();
			int age = Age;
			if (age == 0)
				seed = Main.rand.NextFloat(10f);
			Projectile.localAI[0]++;
			Projectile.timeLeft = 2;
			var owner = Main.player[Projectile.owner];
			if (!owner.active) {
				Projectile.Kill();
				return;
			}
			var ink = Ink;

			if (age < GrowTicks) {
				// growing in front of the book; the owner keeps the target on the cursor
				if (Projectile.owner == Main.myPlayer) {
					target = Main.MouseWorld + offset;
					if (age % 6 == 0)
						Projectile.netUpdate = true;   // others hold the sphere toward the same point
				}
				Projectile.Center = BookPoint(owner, target);
			}
			else if (age < WaitStart || !launched) {
				if (!launched && Projectile.owner != Main.myPlayer)
					Projectile.Center = BookPoint(owner, target);   // wait for the owner's launch (start, target, flight time)
				else if (!launched) {
					launched = true;
					start = Projectile.Center;
					if (Projectile.owner == Main.myPlayer)
						target = Main.MouseWorld + offset;
					var stats = cast?.Spell.FormStats ?? default;
					if (stats.Homing > 0 && Projectile.owner == Main.myPlayer)
						homingFoe = NearestFoe(target, HomingReach)?.whoAmI ?? -1;
					// Accelerate: shorter flight (+50% speed per level)
					flyTicks = (int)MathHelper.Clamp(Vector2.Distance(start, target) / (18f * (1f + 0.5f * stats.Speed)), 8f, 40f);
					Projectile.netUpdate = true;
					SoundEngine.PlaySound(SoundID.Item117 with { Pitch = -0.5f, Volume = 0.6f }, start);
				}
				// Homing: fly to the chosen enemy while it lives
				if (homingFoe >= 0 && Projectile.owner == Main.myPlayer) {
					var foe = Main.npc[homingFoe];
					if (foe.active && SpellCast.CanTarget(foe)) {
						target = foe.Center;
						if (age % 6 == 0)
							Projectile.netUpdate = true;
					}
					else
						homingFoe = -1;
				}
				if (launched && flyTicks > 0) {
					float t = (age - FlyStart + 1) / (float)flyTicks;
					Projectile.Center = Vector2.Lerp(start, target, Easing.Get("sineOut", MathHelper.Clamp(t, 0f, 1f)));
				}
			}
			else
				Projectile.Center = target;
			UpdateMotes();

			// trail: recent flight positions; fades after it stops
			if (age >= FlyStart && age < WaitStart + 6)
				trail.Insert(0, Projectile.Center);
			else if (trail.Count > 0)
				trail.RemoveAt(trail.Count - 1);
			if (trail.Count > TrailLength)
				trail.RemoveAt(trail.Count - 1);

			float r = CoreRadius;
			// lens: faint in flight, stronger while sucking
			float lens = !Burst ? (age < SuckStart ? 0.45f : 0.9f + 0.5f * PulseGlow) : 0.9f * System.Math.Max(0f, 1f - (age - burstAge) / 8f);
			Lenses.Add(Projectile.Center, r * 1.15f, lens);
			Lighting.AddLight(Projectile.Center, ink.ToVector3() * (age < SuckStart ? 0.6f : 1.1f));

			if (age == ExpandStart && !Main.dedServ) {
				SoundEngine.PlaySound(SoundID.Item119 with { Pitch = -0.4f, Volume = 0.8f }, Projectile.Center);
				Shockwaves.Add(Projectile.Center, Radius0 * Scale, Radius0 * Scale * ExpandScale * 3f, 40f, 0.6f, 18);
			}
			if (Sucking) {
				Devour(age);
				// burst right when fully shrunk, with no pause at the small size
				if (age >= SuckStart + Suck)
					Explode();
			}
			if (Burst && age >= burstAge + AfterTicks)
				Projectile.Kill();
		}

		/// <summary>Suck phase: pulls, hits, and fades particles in across the zone.</summary>
		void Devour(int age) {
			var c = Projectile.Center;
			float pull = Pull;
			var ink = Ink;
			int into = age - SuckStart;
			foreach (var npc in Main.ActiveNPCs) {
				if (!SpellCast.CanTarget(npc))
					continue;
				var to = c - npc.Center;
				float dist = to.Length();
				if (dist > pull)
					continue;
				// not bosses or unmovable: speed toward the centre, stronger when closer, with a slight swirl
				if (!npc.boss && npc.knockBackResist > 0f) {
					float k = 1f - dist / pull;
					var want = to.SafeNormalize(Vector2.Zero).RotatedBy(0.35f) * (3f + 10f * k);
					npc.velocity = Vector2.Lerp(npc.velocity, want, 0.2f * MathHelper.Clamp(npc.knockBackResist * 1.5f, 0.3f, 1f));
					if (dist < CoreRadius)
						npc.velocity *= 0.5f;
					if (age % 6 == 0 && Main.netMode == NetmodeID.Server)
						npc.netUpdate = true;
				}
			}
			if (Projectile.owner == Main.myPlayer) {
				if (into % PulseEvery == PulseEvery - 1 && cast != null) {
					var pulse = cast.Fork();
					pulse.DamageScale *= SingularityForm.PulseDamage;
					pulse.RapidOnly = true;
					int index = into / PulseEvery;
					foreach (var npc in Main.ActiveNPCs)
						// spheres of one cast (Split) hit a creature once per pulse: their zones overlap, and otherwise
						// 8 spheres stacked the damage of ~4 on one target
						if (SpellCast.CanTarget(npc) && SpellCast.Reach(npc, c) <= pull && cast.FirstTime(("singularity pulse", npc.whoAmI, index)))
							pulse.HitNPC(npc);
					foreach (var p in Main.ActivePlayers)
						if (p.whoAmI != Projectile.owner && !p.dead && cast.Reaches(p) && Vector2.Distance(p.Center, c) <= pull
							&& cast.FirstTime(("singularity pulse player", p.whoAmI, index)))
							pulse.HitPlayer(p);
				}
				ScreenFx.Shake(0.6f, 0.85f);
			}
			if (Main.dedServ)
				return;
			if (into % 20 == 0)
				SoundEngine.PlaySound(SoundID.Item15 with { Pitch = -0.8f, Volume = 0.5f, MaxInstances = 2 }, c);
			// particles fade in across the whole zone, wider horizontally
			if (into < SpawnWindow)
				for (int i = 0; i < 9; i++) {
					var at = c + new Vector2(Main.rand.NextFloat(-1.7f, 1.7f) * pull, Main.rand.NextFloat(-1.15f, 1.15f) * pull);
					var tangent = (c - at).SafeNormalize(Vector2.UnitY).RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(0.5f, 1.5f);
					AddMote(at, tangent, 0, Main.rand.NextFloat(1.5f, 3f), Main.rand.NextBool(3) ? Color.White : Color.Lerp(ink, Color.White, Main.rand.NextFloat(0.3f)), inward: true);
				}
		}

		/// <summary>Burst: the whole chain at 100% on everyone in range (nobody: a block or point), flash, shock wave, swallowed particles thrown out.</summary>
		void Explode() {
			if (Burst)
				return;
			burstAge = Age;
			var c = Projectile.Center;
			float radius = BurstRadius * (1f + 2f * (Scale - 1f));
			if (Projectile.owner == Main.myPlayer && cast != null) {
				var hit = cast.Fork();
				hit.DamageScale *= SingularityForm.BurstDamage;
				bool any = false;
				foreach (var npc in Main.ActiveNPCs) {
					if (!SpellCast.CanTarget(npc) || SpellCast.Reach(npc, c) > radius)
						continue;
					any = true;   // a creature is in range, so skip the point hit even if a neighbouring sphere already hit it
					if (cast.FirstTime(("singularity burst", npc.whoAmI)))
						hit.HitNPC(npc);
				}
				foreach (var p in Main.ActivePlayers) {
					if (p.whoAmI == Projectile.owner || p.dead || !cast.Reaches(p) || Vector2.Distance(p.Center, c) > radius)
						continue;
					any = true;
					if (cast.FirstTime(("singularity burst player", p.whoAmI)))
						hit.HitPlayer(p);
				}
				// Shatter: shards with the chain fan out from the player through the sphere
				var stats = cast.Spell.FormStats;
				if (stats.Shatter > 0 && cast.FirstTime(("singularity shards", (int)(c.X / 16), (int)(c.Y / 16))))
					SpellBolt.ShardsFrom(cast, c, c - Main.player[Projectile.owner].Center, stats.Shatter, -1);
				if (!any) {
					// digs a diamond of 13 blocks (3x3 plus one on each axis); each Radius widens it by a block, with area
					// digging weaker (a pickaxe hit with chance 0.75 per Radius)
					var tile = c.ToTileCoordinates();
					hit.DigShape = Mining.Diamond(2 + stats.Radius);
					hit.DigShapeChance = System.MathF.Pow(GlyphStats.RadiusDamage, stats.Radius);
					bool solid = false;
					foreach (var o in hit.DigShape)
						if (WorldGen.InWorld(tile.X + o.X, tile.Y + o.Y) && WorldGen.SolidTile(tile.X + o.X, tile.Y + o.Y)) {
							solid = true;
							break;
						}
					if (solid)
						hit.HitTile(tile);
					else
						hit.HitPoint(c);
				}
				HitFx.Frame(c, 0.8f, Vector2.UnitY);
			}
			if (Main.dedServ)
				return;
			SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.3f, Volume = 0.9f }, c);
			SoundEngine.PlaySound(SoundID.Item122 with { Pitch = 0.2f, Volume = 0.6f }, c);
			Shockwaves.Add(c, 0f, radius * 1.6f, 70f, 1.1f, 26);
			// everything swallowed flies back out and fades; particles still in flight go out too
			var ink = Ink;
			foreach (var color in swallowed)
				SpitOut(c, color);
			for (int i = 0; i < 40; i++)
				SpitOut(c, Main.rand.NextBool(3) ? Color.White : ink);
			swallowed.Clear();
			for (int i = 0; i < motes.Count; i++) {
				var m = motes[i];
				if (!m.Inward)
					continue;
				m.Inward = false;
				m.Vel = (m.Pos - c).SafeNormalize(Main.rand.NextVector2Unit()) * Main.rand.NextFloat(4f, 10f);
				m.Age = 0;
				m.Life = Main.rand.Next(20, 36);
				motes[i] = m;
			}
		}

		void SpitOut(Vector2 c, Color color) {
			var dir = Main.rand.NextVector2Unit();
			AddMote(c + dir * Main.rand.NextFloat(2f, 14f), dir * Main.rand.NextFloat(5f, 17f), Main.rand.Next(22, 44), Main.rand.NextFloat(1.8f, 3.2f), color, inward: false);
		}

		// ---------------- particles

		/// <summary>A particle. An inward one (<see cref="Inward"/>) lives until it reaches the core: it fades in over 10 ticks and accelerates, so far ones arrive before the burst; reaching the core swallows it (colour remembered). An outward one flies after the burst, slowing and fading over its life.</summary>
		struct Mote
		{
			public Vector2 Pos, Vel;
			public int Age, Life;
			public float Size;
			public Color Color;
			public bool Inward;
		}

		const int MaxMotes = 700;

		void AddMote(Vector2 at, Vector2 vel, int life, float size, Color color, bool inward) {
			if (motes != null && motes.Count < MaxMotes)
				motes.Add(new Mote { Pos = at, Vel = vel, Life = life, Size = size, Color = color, Inward = inward });
		}

		void UpdateMotes() {
			var c = Projectile.Center;
			float core = CoreRadius;
			for (int i = motes.Count - 1; i >= 0; i--) {
				var m = motes[i];
				m.Age++;
				if (m.Inward) {
					var to = c - m.Pos;
					float d = to.Length();
					var dir = to / System.Math.Max(d, 0.001f);
					// speed splits into "toward the centre" and "sideways": the inward part grows with an acceleration that
					// itself grows over time (far ones make it), the sideways part decays and is barely fed: a funnel, not an orbit
					float accel = 0.2f + 0.05f * m.Age + (Sucking && Age > SuckStart + Suck - Rush ? 1.6f : 0f);
					float radial = Vector2.Dot(m.Vel, dir) + accel;
					var side = (m.Vel - dir * Vector2.Dot(m.Vel, dir)) * 0.86f + dir.RotatedBy(MathHelper.PiOver2) * radial * 0.03f;
					m.Vel = dir * System.Math.Max(radial, 0f) + side;
					if (d <= core * 0.7f || m.Vel.Length() >= d) {
						if (swallowed.Count < 400)
							swallowed.Add(m.Color);
						motes.RemoveAt(i);
						continue;
					}
				}
				else {
					if (m.Age >= m.Life) {
						motes.RemoveAt(i);
						continue;
					}
					m.Vel *= 0.93f;
				}
				m.Pos += m.Vel;
				motes[i] = m;
			}
		}

		void DrawMotes() {
			if (motes == null)
				return;
			foreach (var m in motes) {
				// fade in over 10 ticks; outward ones fade over their life
				float fade = m.Inward ? System.Math.Min(1f, m.Age / 10f) : 1f - m.Age / (float)System.Math.Max(1, m.Life);
				if (fade <= 0f)
					continue;
				float speed = m.Vel.Length();
				if (speed > 1.5f)
					PearlInk.Streak(m.Pos - m.Vel * 1.5f, m.Vel.ToRotation(), System.Math.Min(speed * 2f, 90f) + m.Size * 2f, m.Size * 1.5f, m.Color * (0.8f * fade));
				SoftGlow.Draw(m.Pos, Color.Lerp(m.Color, Color.White, 0.4f) * fade, m.Size * 1.2f);
			}
		}

		// ---------------- drawing

		public override bool PreDraw(ref Color lightColor) {
			int age = Age;
			var ink = Ink;
			var c = Projectile.Center;
			DrawTrail();
			DrawCore();
			// burst flash
			if (Burst) {
				int since = age - burstAge;
				float k = System.Math.Max(0f, 1f - since / 14f);
				float radius = BurstRadius * (1f + 2f * (Scale - 1f));
				if (k > 0f) {
					SoftGlow.Draw(c, Color.White * k, radius * 0.6f * (0.6f + 0.4f * k));
					SoftGlow.Draw(c, ink * k, radius * (1.1f - 0.3f * k));
					Strokes.Star(c, radius * 0.9f * k, ink, k);
				}
			}
			DrawMotes();
			return false;
		}

		void DrawCore() {
			float r = CoreRadius;
			if (r < 0.5f || Main.dedServ)
				return;
			coreFx ??= ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/SingularityCore", AssetRequestMode.ImmediateLoad);
			noise ??= ModContent.Request<Texture2D>("ArcaneSyntax/Assets/FX/CloudNoise", AssetRequestMode.ImmediateLoad);
			var fx = coreFx.Value;
			fx.Parameters["time"]?.SetValue(Main.GlobalTimeWrappedHourly);
			fx.Parameters["alpha"]?.SetValue(1f);
			fx.Parameters["disc"]?.SetValue(1f / QuadK);
			fx.Parameters["spin"]?.SetValue(Sucking ? 1f : 0.2f);
			fx.Parameters["pulse"]?.SetValue(PulseGlow);
			fx.Parameters["seed"]?.SetValue(seed);
			fx.Parameters["ink"]?.SetValue(Ink.ToVector3());
			fx.Parameters["noiseTex"]?.SetValue(noise.Value);
			float size = r * QuadK * 2f;
			var sb = Main.spriteBatch;
			sb.End();
			sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, fx, Main.GameViewMatrix.TransformationMatrix);
			sb.Draw(Strokes.Pixel, Projectile.Center - Main.screenPosition, null, Color.White, 0f, new Vector2(0.5f), new Vector2(size), SpriteEffects.None, 0f);
			sb.End();
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
		}

		/// <summary>Flight trail: a ribbon wider than the core that thins quickly toward the tail.</summary>
		void DrawTrail() {
			if (trail == null || trail.Count < 2)
				return;
			float r = Radius0 * Scale;
			Ribbons.Draw(trail, t => r * 1.7f * System.MathF.Pow(1f - t, 1.8f), Ink, 1f, Main.GlobalTimeWrappedHourly * 4f);
		}

		static NPC NearestFoe(Vector2 at, float reach) {
			NPC best = null;
			float bestDist = reach;
			foreach (var npc in Main.ActiveNPCs) {
				if (!SpellCast.CanTarget(npc) || npc.friendly)
					continue;
				float d = Vector2.Distance(npc.Center, at);
				if (d < bestDist) {
					bestDist = d;
					best = npc;
				}
			}
			return best;
		}

		public override void Unload() {
			coreFx = null;
			noise = null;
		}
	}
}
