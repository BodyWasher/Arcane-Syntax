using System.Linq;
using System.Collections.Generic;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Status;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Forms.Orbital
{
	/// <summary>
	/// The held column of Orbital Strike. Lives while the owner holds the button and casts keep arriving; follows the cursor
	/// down to the first solid surface (or 40 tiles). Phases: a thin flickering aiming beam (<see cref="Warn"/> ticks), the
	/// burn (every <see cref="Pulse"/> runs the whole chain on everyone in the column), then a fade (<see cref="FadeTicks"/>).
	/// The column goes through the pixel layer, the aiming beam and ground effects through ordinary drawing.
	/// ai[0] = width, ai[1] = 24-bit RGB colour, ai[2] = Split part index (+1000 once fading). The owner drives the position;
	/// other clients receive it over the network.
	/// </summary>
	public class OrbitalStrike : ModProjectile, IPixelated
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.FallingStar}";   // never drawn

		public const int Warn = 24;
		public const int FadeTicks = 12;
		/// <summary>The column fades if no cast arrives within the spell's cast interval plus this many ticks. Not tied to the button: scrolls fire a burst without holding it.</summary>
		const int ExpireSlack = 4;
		int interval = 12;
		const int MaxDepthTiles = 150;   // a cursor held high must not leave the column hanging in the air
		const float SkyHeight = 1400f;
		const float Follow = 0.1f;   // fraction of the way to the cursor per tick

		static Asset<Effect> beam;
		static Asset<Texture2D> noise, pourStrands, boltLine;
		static Asset<Effect> boltFx;

		/// <summary>The quad is wider than the hit width so colour strands spread past the beam edge and fade.</summary>
		const float QuadScale = 1.6f;

		/// <summary>Side-light quad width relative to the beam quad (the same shader draws it, so there are no slice seams).</summary>
		const float SideSpread = 2.5f;

		/// <summary>
		/// Lightning: a vertex ribbon drawn with <c>OrbitalBolt.fx</c>. Joints chase their own targets and sway; every few
		/// ticks one joint gets a new target so the bolt stays alive without flickering between shapes. Points are stored
		/// relative to the ground, so the bolt follows the column.
		/// </summary>
		class Bolt
		{
			public Vector2 From, To;   // relative to the hit point
			public float[] Bend, Target, Phase, At;   // At: joint position along the bolt (0..1, uneven)
			public float Amp, Thick;
			public int Born, Life, NextSnap;
			public bool Ground;
		}

		/// <summary>Simultaneous bolts along the column and at the ground.</summary>
		const int ColumnBolts = 2, GroundBolts = 3;
		List<Bolt> bolts;   // created in AI: a field initializer would be shared by all projectiles
		static readonly VertexPositionColorTexture[] strip = new VertexPositionColorTexture[64];

		/// <summary>Own particles instead of vanilla dust: drag-slowed streak sparks and heavy embers, capped at <see cref="MaxSparks"/>. Created in AI (a field initializer would be shared).</summary>
		struct Spark
		{
			public Vector2 Pos, Vel;
			public int Age, Life;
			public float Size;
			public Color Color;
			public bool Heavy;
		}

		const int MaxSparks = 1100;
		List<Spark> sparks;

		void AddSpark(Vector2 at, Vector2 vel, int life, float size, Color color, bool heavy) {
			if (sparks.Count < MaxSparks)
				sparks.Add(new Spark { Pos = at, Vel = vel, Life = life, Size = size, Color = color, Heavy = heavy });
		}

		void UpdateSparks() {
			for (int i = sparks.Count - 1; i >= 0; i--) {
				var p = sparks[i];
				if (++p.Age >= p.Life) {
					sparks.RemoveAt(i);
					continue;
				}
				if (p.Heavy)
					p.Vel.Y += 0.25f;
				p.Vel *= p.Heavy ? 0.97f : 0.92f;
				p.Pos += p.Vel;
				sparks[i] = p;
			}
		}

		void DrawSparks() {
			if (sparks == null)
				return;
			foreach (var p in sparks) {
				float u = p.Age / (float)p.Life;
				float fade = (u < 0.1f ? u / 0.1f : 1f - (u - 0.1f) / 0.9f);
				float speed = p.Vel.Length();
				var col = p.Heavy ? Color.Lerp(p.Color, new Color(255, 120, 60), u * 0.6f) : p.Color;
				if (speed > 1.5f)
					PearlInk.Streak(p.Pos - p.Vel * 1.5f, p.Vel.ToRotation(), speed * 2f + p.Size * 2f, p.Size * 1.6f, col * (0.8f * fade));
				SoftGlow.Draw(p.Pos, Color.Lerp(col, Color.White, 0.5f) * fade, p.Size * (1f - 0.4f * u));
			}
		}

		SpellCast cast;
		float offset;            // offset of the Split part from the cursor (owner only)
		int lastPulse;           // age at the last cast
		int fadeAt = -1;         // age when fading began
		bool grounded;
		Vector2 ground;
		Point groundTile;
		float seed;

		float BeamWidth => Projectile.ai[0];
		int Part => (int)Projectile.ai[2] % 1000;
		bool Ending => Projectile.ai[2] >= 1000f;
		int Age => (int)Projectile.localAI[0];

		/// <summary>Still aiming (thin beam), not hitting yet.</summary>
		public bool Warming => Age < Warn;

		Color Ink {
			get {
				int rgb = (int)Projectile.ai[1];
				return new Color((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
			}
		}

		/// <summary>This player's live (not fading) column for Split part <paramref name="part"/>.</summary>
		public static OrbitalStrike Find(Player owner, int part) {
			int type = ModContent.ProjectileType<OrbitalStrike>();
			foreach (var p in Main.ActiveProjectiles)
				if (p.type == type && p.owner == owner.whoAmI && p.ModProjectile is OrbitalStrike s && !s.Ending && s.Part == part)
					return s;
			return null;
		}

		public static void Spawn(SpellCast cast, Vector2 aim, float width, float offset, int part) {
			var ink = cast.Spell.Ink;
			int id = Projectile.NewProjectile(cast.Source, aim + new Vector2(offset, 0f), Vector2.Zero, ModContent.ProjectileType<OrbitalStrike>(), 0, 0f,
				cast.Caster.whoAmI, width, (ink.R << 16) | (ink.G << 8) | ink.B, part);
			if (Main.projectile[id].ModProjectile is OrbitalStrike s) {
				s.cast = cast.Fork();
				s.offset = offset;
				s.interval = System.Math.Max(4, cast.Spell.UseTimeFor(cast.Book.FreeWeight));
			}
			SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.4f, Volume = 0.5f }, aim);
		}

		/// <summary>Next cast while the button is held: refreshes the cast copy and pulses (after aiming).</summary>
		public void Pulse(SpellCast spellCast, float width) {
			cast = spellCast.Fork();
			lastPulse = Age;
			interval = System.Math.Max(4, spellCast.Spell.UseTimeFor(spellCast.Book.FreeWeight));
			Projectile.ai[0] = width;
			if (Age >= Warn)
				Strike();
		}

		public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2400;

		public override void SetDefaults() {
			Projectile.width = 8;
			Projectile.height = 8;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 2;
		}

		void ProbeGround() {
			var start = Projectile.Center.ToTileCoordinates();
			int x = start.X, y = start.Y;
			for (int up = 0; up < 20 && Solid(x, y) && Solid(x, y - 1); up++)
				y--;
			for (int d = 0; d < MaxDepthTiles; d++, y++) {
				if (Solid(x, y)) {
					grounded = true;
					groundTile = new Point(x, y);
					ground = new Vector2(Projectile.Center.X, y * 16f);
					return;
				}
			}
			grounded = false;
			ground = Projectile.Center + new Vector2(0f, MaxDepthTiles * 16f);
		}

		static bool Solid(int x, int y) {
			if (!WorldGen.InWorld(x, y))
				return false;
			var t = Main.tile[x, y];
			// solid blocks only: the column burns through platforms
			return t.HasUnactuatedTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType];
		}

		public override void AI() {
			sparks ??= new List<Spark>();
			UpdateSparks();
			int age = Age;
			if (age == 0)
				seed = Main.rand.NextFloat(10f);
			Projectile.localAI[0]++;
			Projectile.timeLeft = 2;
			var owner = Main.player[Projectile.owner];

			// owner follows the cursor; fades when casts stop (released, out of mana)
			if (Projectile.owner == Main.myPlayer) {
				var target = Main.MouseWorld + new Vector2(offset, 0f);
				var stats = cast?.Spell.FormStats ?? default;
				// Homing: lean toward the nearest enemy near the cursor
				if (stats.Homing > 0 && NearestFoe(target, HomingReach) is NPC foe)
					target = Vector2.Lerp(target, foe.Center, 0.75f);
				// Accelerate: follows the cursor faster (+60% per level, capped at 40% of the way per tick)
				Projectile.Center = Vector2.Lerp(Projectile.Center, target, System.Math.Min(0.4f, Follow * (1f + 0.6f * stats.Speed)));
				if (!Ending && (!owner.active || owner.dead || age - lastPulse > interval + ExpireSlack)) {
					Projectile.ai[2] = Part + 1000;
					Projectile.netUpdate = true;
				}
				else if (age % 6 == 0)
					Projectile.netUpdate = true;
			}
			if (Ending && fadeAt < 0)
				fadeAt = age;
			if (fadeAt >= 0 && age - fadeAt >= FadeTicks || !owner.active) {
				Projectile.Kill();
				return;
			}
			ProbeGround();
			if (!Main.dedServ) {
				KeepBolts(age);
				CrawlBolts();
			}

			var ink = Ink;
			if (age < Warn) {
				Lighting.AddLight(ground, ink.ToVector3() * (0.2f + 0.4f * age / Warn));
				return;
			}
			int b = age - Warn;
			if (b == 0)
				Ignite();
			float fade = fadeAt >= 0 ? 1f - (age - fadeAt) / (float)FadeTicks : 1f;
			LightCone(ink, fade);
			if (Main.dedServ || fade <= 0f)
				return;
			// ground impact: many sparks fanning up and sideways, some falling as embers
			float half = BeamWidth * 0.5f;
			if (grounded) {
				for (int i = 0; i < 26; i++) {
					float across = Main.rand.NextFloat(-1f, 1f);
					bool heavy = Main.rand.NextBool(3);
					var vel = new Vector2(across * Main.rand.NextFloat(2f, 9f), -Main.rand.NextFloat(heavy ? 4f : 2f, heavy ? 10f : 8f));
					AddSpark(ground + new Vector2(across * half * 0.85f, -2f), vel, Main.rand.Next(14, heavy ? 40 : 26), Main.rand.NextFloat(2f, 3.6f),
						Main.rand.NextBool(3) ? Color.White : Color.Lerp(ink, Color.White, Main.rand.NextFloat(0.3f)), heavy);
				}
				// fast low sparks skimming the ground outward from the centre
				for (int i = 0; i < 10; i++) {
					float side = Main.rand.NextBool() ? 1f : -1f;
					AddSpark(ground + new Vector2(side * Main.rand.NextFloat(0f, half * 0.5f), -Main.rand.NextFloat(1f, 5f)),
						new Vector2(side * Main.rand.NextFloat(6f, 16f), -Main.rand.NextFloat(0f, 1.2f)), Main.rand.Next(12, 26),
						Main.rand.NextFloat(1.8f, 3f), Main.rand.NextBool(2) ? Color.White : Color.Lerp(ink, Color.White, 0.4f), false);
				}
				// a few tall embers that fall back
				for (int i = 0; i < 3; i++)
					AddSpark(ground + new Vector2(Main.rand.NextFloat(-0.3f, 0.3f) * half, -4f),
						new Vector2(Main.rand.NextFloat(-5f, 5f), -Main.rand.NextFloat(12f, 18f)), Main.rand.Next(40, 60),
						Main.rand.NextFloat(2.4f, 3.4f), Color.Lerp(ink, Color.White, 0.5f), true);
			}
			// edge light: sparks fly outward from each side
			for (int side = -1; side <= 1; side += 2) {
				if (!Main.rand.NextBool(2))
					continue;
				var at = new Vector2(ground.X + side * half * 0.92f, ground.Y - Main.rand.NextFloat(20f, 520f));
				AddSpark(at, new Vector2(side * Main.rand.NextFloat(3f, 8f), Main.rand.NextFloat(-0.6f, 0.6f)), Main.rand.Next(12, 22),
					Main.rand.NextFloat(1.6f, 2.6f), Main.rand.NextBool(3) ? Color.White : ink, false);
				Lighting.AddLight(new Vector2(ground.X + side * (half + 80f), ground.Y - 120f), ink.ToVector3() * (0.9f * fade));
			}
			if (Projectile.owner == Main.myPlayer) {
				ScreenFx.Shake(1.6f * fade, 0.85f);
				if (b % 24 == 0)
					SoundEngine.PlaySound(SoundID.Item15 with { Pitch = -0.5f, Volume = 0.45f, MaxInstances = 2 }, ground);
			}
		}

		/// <summary>World light as a cone: widest and brightest at the ground, narrowing and fading over <see cref="LightHeight"/>; flashes on each pulse and decays over 10 ticks. Light points sit on a grid (rows 40 px apart, 48 px within a row).</summary>
		void LightCone(Color ink, float fade) {
			float pulse = 1f + 0.8f * System.MathF.Exp(-(Age - lastPulse) * 0.3f);
			var c = ink.ToVector3();
			float half = BeamWidth * 0.5f;
			for (float up = 0f; up < LightHeight; up += 40f) {
				float h = up / LightHeight;
				float reach = half * MathHelper.Lerp(1.5f, 0.35f, h);
				float power = (1f - h) * (1f - h) * 1.4f * fade * pulse;
				for (float x = -reach; x <= reach + 1f; x += 48f) {
					float edge = 1f - System.Math.Abs(x) / (reach + 1f) * 0.6f;
					Lighting.AddLight(new Vector2(ground.X + x, ground.Y - 8f - up), c * (power * edge));
				}
			}
		}

		const float LightHeight = 760f;

		/// <summary>The column ignites: impact frame, big refraction ring, sound; the first pulse fires at once.</summary>
		void Ignite() {
			if (!Main.dedServ) {
				HitFx.Frame(ground, 1f, Vector2.UnitY);
				Shockwaves.Add(ground, 0f, 320f + BeamWidth, 60f, 1.1f, 26);
				SoundEngine.PlaySound(SoundID.Item122 with { Pitch = -0.3f, Volume = 0.9f }, ground);
				SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.6f, Volume = 0.6f }, ground);
			}
			Strike();
			// hit stop after the first pulse, so it is not counted as a Shatter on a held target
			if (!Main.dedServ && Projectile.owner == Main.myPlayer) {
				HitStop.Freeze(ground, 3);
				ImpactFrame.Flash(2);
			}
		}

		/// <summary>Lab (/as state): number of column pulses in the last 60 ticks.</summary>
		public static int PulsesLastSecond => pulseTicks.Count(t => Main.GameUpdateCount - t < 60);
		static readonly System.Collections.Generic.Queue<uint> pulseTicks = new();

		/// <summary>One pulse: everything in the column gets the chain; with nobody there it hits the ground or a point.</summary>
		void Strike() {
			pulseTicks.Enqueue(Main.GameUpdateCount);
			while (pulseTicks.Count > 0 && Main.GameUpdateCount - pulseTicks.Peek() >= 60)
				pulseTicks.Dequeue();
			int n = strikes++;
			bool full = n % OrbitalForm.FullEvery == 0;
			if (full && !Main.dedServ && Projectile.owner == Main.myPlayer)
				Shockwaves.Add(ground, 0f, BeamWidth * 0.9f, 30f, 0.35f, 14);
			if (Projectile.owner != Main.myPlayer || cast == null)
				return;
			cast.RapidOnly = !full;
			cast.SkipSlowEffects = n % (OrbitalForm.FullEvery * 3) != 0;   // control and healing only every 30 ticks
			float half = BeamWidth * 0.5f;
			// hits the whole visible column, from its top to the ground: the ground is searched up to 150 tiles down, so a
			// 1400 px hit zone above it would let a high boss pass through the beam untouched
			int columnTop = (int)System.Math.Min(BeamTop, Projectile.Center.Y - SkyHeight);
			var column = new Rectangle((int)(ground.X - half), columnTop, (int)BeamWidth, (int)(ground.Y - columnTop) + 8);
			bool any = false;
			foreach (var npc in Main.ActiveNPCs) {
				if (!SpellCast.CanTarget(npc) || !npc.Hitbox.Intersects(column))
					continue;
				cast.HitNPC(npc);
				any = true;
			}
			// allies in the column: healing and blessings (harm only in PvP)
			foreach (var p in Main.ActivePlayers) {
				if (p.whoAmI == Projectile.owner || p.dead || !cast.Reaches(p) || !p.Hitbox.Intersects(column))
					continue;
				cast.HitPlayer(p);
				any = true;
			}
			if (any)
				return;
			// digging: a row of 5 blocks (+2 each side per Radius) on every pulse, not just full ones; other terrain
			// and point hits only on full pulses
			int radius = cast.Spell.FormStats.Radius;
			int halfRow = 2 + 2 * radius;
			if (grounded && DigTop(halfRow) is Point top) {
				var dig = cast.Fork();
				dig.DigShape = Mining.Row(halfRow);
				dig.DigShapeChance = System.MathF.Pow(GlyphStats.RadiusDamage, radius);
				if (full)
					dig.HitTile(top);
				else {
					dig.DigOnly = true;
					dig.HitTile(top);
				}
			}
			else if (full)
				cast.HitPoint(ground);
		}

		/// <summary>Top of the shaft: the highest solid block within ±<paramref name="half"/> under the column (the dug row starts there).</summary>
		Point? DigTop(int half) {
			int cx = (int)(Projectile.Center.X / 16f);
			int from = System.Math.Min((int)(Projectile.Center.Y / 16f), groundTile.Y);   // scan down from the cursor so roofs above it stay untouched
			Point? best = null;
			for (int x = cx - half; x <= cx + half; x++)
				for (int y = from; y < from + MaxDepthTiles; y++)
					if (Solid(x, y)) {
						if (best == null || y < best.Value.Y)
							best = new Point(cx, y);
						break;
					}
			return best;
		}

		int strikes;

		/// <summary>Homing: how far from the cursor (px) the column looks for an enemy.</summary>
		const float HomingReach = 240f;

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

		// ---------------- drawing

		public bool UsePixelLayer => Age >= Warn;

		public void DrawPixelated() => DrawColumn();

		void DrawColumn() {
			int age = Age;
			int b = age - Warn;
			if (b < 0)
				return;
			float fadeIn = MathHelper.Clamp((b + 1) / 3f, 0f, 1f);
			float end = fadeAt >= 0 ? MathHelper.Clamp((age - fadeAt) / (float)FadeTicks, 0f, 1f) : 0f;
			float burst = System.MathF.Exp(-b * 0.15f);
			float breathe = 1f + 0.04f * System.MathF.Sin(age * 0.21f + seed);
			float width = BeamWidth * breathe * (1f + 0.12f * burst) * (1f - 0.9f * end * end);
			ColumnQuad(new Vector2(ground.X, BeamTop), ground + new Vector2(0f, BelowGround), width * QuadScale, fadeIn * (1f - end * end * 0.6f), burst, 1f, 400f, BelowGround, SideSpread);
			DrawBolts(1f - end);
		}

		/// <summary>Top of the column: two screens above the screen top, so the edge never shows or moves with the cursor; for a far column no lower than <see cref="SkyHeight"/> above the ground.</summary>
		float BeamTop => System.Math.Min(ground.Y - SkyHeight, Main.screenPosition.Y - 2f * Main.screenHeight / Main.GameViewMatrix.Zoom.Y);

		/// <summary>How far the column sinks into the ground, fading softly so the bottom has no hard edge.</summary>
		const float BelowGround = 30f;

		/// <summary>Column quad for the shader (the batch starts with the view matrix). <paramref name="fadeTop"/> and <paramref name="fadeBottom"/> are in pixels; the shader pattern is world-anchored.</summary>
		void ColumnQuad(Vector2 top, Vector2 bottom, float width, float alpha, float burst, float dense, float fadeTop, float fadeBottom, float spread = 1f) {
			if (alpha <= 0.005f || width < 0.5f || Main.dedServ)
				return;
			beam ??= ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/OrbitalBeam", AssetRequestMode.ImmediateLoad);
			noise ??= ModContent.Request<Texture2D>("ArcaneSyntax/Assets/FX/CloudNoise", AssetRequestMode.ImmediateLoad);
			var fx = beam.Value;
			float len = Vector2.Distance(top, bottom);
			fx.Parameters["time"]?.SetValue(Main.GlobalTimeWrappedHourly);
			fx.Parameters["alpha"]?.SetValue(alpha);
			fx.Parameters["burst"]?.SetValue(burst);
			fx.Parameters["lengthRepeat"]?.SetValue(len / System.Math.Max(width, 1f));
			fx.Parameters["alongStart"]?.SetValue(top.Y / System.Math.Max(width, 1f));
			fx.Parameters["fadeTop"]?.SetValue(fadeTop / System.Math.Max(len, 1f));
			fx.Parameters["fadeBottom"]?.SetValue(fadeBottom / System.Math.Max(len, 1f));
			fx.Parameters["seed"]?.SetValue(seed);
			fx.Parameters["widthPx"]?.SetValue(width);
			fx.Parameters["dense"]?.SetValue(dense);
			fx.Parameters["inner"]?.SetValue(1f / spread);
			fx.Parameters["ink"]?.SetValue(Ink.ToVector3());
			fx.Parameters["noiseTex"]?.SetValue(noise.Value);
			pourStrands ??= ModContent.Request<Texture2D>("ArcaneSyntax/Assets/FX/BeamStreaks", AssetRequestMode.ImmediateLoad);
			fx.Parameters["pourTex"]?.SetValue(pourStrands.Value);
			var sb = Main.spriteBatch;
			sb.End();
			sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, fx, Main.GameViewMatrix.TransformationMatrix);
			sb.Draw(Strokes.Pixel, top - Main.screenPosition, null, Color.White, (bottom - top).ToRotation(), new Vector2(0f, 0.5f), new Vector2(len, width * spread), SpriteEffects.None, 0f);
			sb.End();
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
		}

		public override bool PreDraw(ref Color lightColor) {
			int age = Age;
			var ink = Ink;
			float half = BeamWidth * 0.5f;
			if (age < Warn) {
				// aiming: a thin beam flickering faster and brighter, with a light patch on the ground
				float k = age / (float)Warn;
				float tell = MathHelper.Clamp(age / 6f, 0f, 1f);
				float flick = 0.55f + 0.45f * System.MathF.Sin(age * (0.6f + 1.6f * k));
				ColumnQuad(new Vector2(ground.X, BeamTop), ground, 70f + 40f * k, (0.55f + 0.45f * k) * flick * tell, 0f, 0f, 400f, 20f);   // the quad is wider than the line: in a narrow one the shader line shrinks to sub-pixel width
				DrawBolts(flick);
				SoftGlow.DrawFlat(ground, ink * (0.25f + 0.45f * k * flick), half * (0.6f + 0.6f * k), half * 0.22f);
				return false;
			}
			if (!PixelLayer.Active)
				DrawColumn();
			int b = age - Warn;
			float fade = fadeAt >= 0 ? 1f - MathHelper.Clamp((age - fadeAt) / (float)FadeTicks, 0f, 1f) : 1f;
			if (Part == 0)   // one shade for all Split columns, or it would darken threefold
				DrawFocus(MathHelper.Clamp(b / 10f, 0f, 1f) * fade);
			// ground: a flash at the start and a glow spread along the surface
			float flash = 1f - MathHelper.Clamp(b / 6f, 0f, 1f);
			if (flash > 0f) {
				SoftGlow.Draw(ground, Color.White * flash, half * 1.6f);
				Strokes.Star(ground - new Vector2(0f, 4f), half * 1.8f * flash, ink, flash);
			}
			float pulse = 1f + 0.5f * System.MathF.Exp(-(age - lastPulse) * 0.3f);
			SoftGlow.Draw(ground, ink * (0.4f * fade), half * 0.9f);
			SoftGlow.DrawFlat(ground, ink * (0.6f * fade * pulse), half * 2.2f, half * 0.4f);
			SoftGlow.DrawFlat(ground, Color.Lerp(ink, Color.White, 0.6f) * (0.5f * fade * pulse), half * 1.3f, half * 0.2f);
			SoftGlow.DrawFlat(ground, Color.White * (0.55f * fade), half * 0.6f, half * 0.1f);
			DrawSparks();
			return false;
		}

		/// <summary>Keeps the bolt count: one thin bolt while aiming, <see cref="ColumnBolts"/> along the column and <see cref="GroundBolts"/> at the impact while burning, fewer when fading. Expired bolts are replaced.</summary>
		void KeepBolts(int age) {
			bolts ??= new List<Bolt>();
			bolts.RemoveAll(b => age - b.Born >= b.Life);
			int column = 0, groundCount = 0;
			foreach (var b in bolts)
				if (b.Ground)
					groundCount++;
				else
					column++;
			bool warn = age < Warn;
			bool ending = fadeAt >= 0;
			int wantColumn = warn ? 0 : ending ? 1 : ColumnBolts;   // while aiming there is only the thin beam
			int wantGround = warn || !grounded ? 0 : ending ? 1 : GroundBolts;
			for (; column < wantColumn; column++)
				bolts.Add(ColumnBolt(age, warn));
			for (; groundCount < wantGround; groundCount++)
				bolts.Add(GroundBolt(age));
		}

		/// <summary>A bolt along the column: from the screen top to the ground, with a wide sway across.</summary>
		Bolt ColumnBolt(int age, bool warn) {
			float half = BeamWidth * 0.5f;
			float top = System.Math.Max(-SkyHeight, Main.screenPosition.Y - 120f - ground.Y);
			var b = new Bolt {
				From = new Vector2(Main.rand.NextFloat(-0.35f, 0.35f) * half, top),
				To = new Vector2(Main.rand.NextFloat(-0.35f, 0.35f) * half, 0f),
				Bend = new float[Main.rand.Next(7, 11)],
				Amp = warn ? 18f : half * 0.5f,
				Thick = warn ? 7f : Main.rand.NextFloat(26f, 34f),
				Born = age,
				Life = warn ? Main.rand.Next(6, 10) : Main.rand.Next(12, 22),
			};
			Zigzag(b);
			return b;
		}

		/// <summary>A bolt from the impact point, up and sideways: shorter and sharper.</summary>
		Bolt GroundBolt(int age) {
			float half = BeamWidth * 0.5f;
			var from = new Vector2(Main.rand.NextFloat(-0.45f, 0.45f) * half, -4f);
			float angle = -MathHelper.PiOver2 + Main.rand.NextFloat(-1.3f, 1.3f);
			var b = new Bolt {
				From = from,
				To = from + angle.ToRotationVector2() * Main.rand.NextFloat(120f, 260f),
				Bend = new float[Main.rand.Next(4, 6)],
				Amp = 30f,
				Thick = Main.rand.NextFloat(16f, 22f),
				Born = age,
				Life = Main.rand.Next(7, 13),
				Ground = true,
			};
			Zigzag(b);
			return b;
		}

		/// <summary>Uneven zigzag so it does not read as procedural: joints are spaced irregularly, a side sometimes holds for two joints, the sway varies, and now and then a joint lunges past it.</summary>
		static void Zigzag(Bolt b) {
			int n = b.Bend.Length;
			b.Target = new float[n];
			b.Phase = new float[n];
			b.At = new float[n];
			float sum = 0f;
			for (int i = 0; i < n; i++)
				b.At[i] = sum += Main.rand.NextFloat(0.6f, 1.6f);
			sum += Main.rand.NextFloat(0.6f, 1.6f);
			float side = Main.rand.NextBool() ? 1f : -1f;
			for (int i = 0; i < n; i++) {
				b.At[i] /= sum;
				if (Main.rand.NextFloat() < 0.7f)
					side = -side;
				b.Bend[i] = b.Target[i] = side * Pick(b.Amp);
				b.Phase[i] = Main.rand.NextFloat(MathHelper.TwoPi);
			}
			b.NextSnap = b.Born + Main.rand.Next(6, 12);
		}

		/// <summary>Joint sway: usually 15-100% of <paramref name="amp"/>, every eighth a lunge up to 120%.</summary>
		static float Pick(float amp) => amp * (Main.rand.NextBool(8) ? Main.rand.NextFloat(1f, 1.2f) : Main.rand.NextFloat(0.15f, 1f));

		/// <summary>Each tick joints chase their targets and sway; on a timer one joint gets a new target on the same or the other side.</summary>
		void CrawlBolts() {
			if (bolts == null)
				return;
			int age = Age;
			foreach (var b in bolts) {
				if (age >= b.NextSnap) {
					int j = Main.rand.Next(b.Target.Length);
					b.Target[j] = (Main.rand.NextBool() ? 1f : -1f) * Pick(b.Amp);
					b.NextSnap = age + Main.rand.Next(6, 12);
				}
				for (int i = 0; i < b.Bend.Length; i++) {
					float sway = System.MathF.Sin(b.Phase[i] + age * 0.22f) * b.Amp * 0.1f;
					b.Bend[i] = MathHelper.Lerp(b.Bend[i], b.Target[i] + sway, 0.2f);
				}
			}
		}

		static Matrix Transform => Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y, 0f) * Main.GameViewMatrix.TransformationMatrix
			* Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, -1, 1);

		static float Along(Bolt b, int i, int n) => i == 0 ? 0f : i == n - 1 ? 1f : b.At[i - 1];

		/// <summary>Builds the bolt ribbon: points offset along the bolt, diamond-shaped width (zero at the ends), normals from neighbours.</summary>
		int BuildBolt(Bolt b, float widen, float alpha) {
			int n = b.Bend.Length + 2;
			var dir = (b.To - b.From).SafeNormalize(Vector2.UnitY);
			var across = dir.RotatedBy(MathHelper.PiOver2);
			System.Span<Vector2> pts = stackalloc Vector2[n];
			for (int i = 0; i < n; i++) {
				float t = Along(b, i, n);
				float off = i == 0 || i == n - 1 ? 0f : b.Bend[i - 1];
				pts[i] = ground + Vector2.Lerp(b.From, b.To, t) + across * off;
			}
			float len = Vector2.Distance(b.From, b.To);
			for (int i = 0; i < n; i++) {
				float t = Along(b, i, n);
				var tan = (pts[System.Math.Min(n - 1, i + 1)] - pts[System.Math.Max(0, i - 1)]).SafeNormalize(dir);
				var nrm = tan.RotatedBy(MathHelper.PiOver2);
				// narrow the ribbon at sharp bends, or its edges overlap into a triangle
				float bendK = 1f;
				if (i > 0 && i < n - 1) {
					float cos = Vector2.Dot((pts[i] - pts[i - 1]).SafeNormalize(dir), (pts[i + 1] - pts[i]).SafeNormalize(dir));
					bendK = MathHelper.Lerp(0.15f, 1f, MathHelper.Clamp((cos + 0.1f) / 1.0f, 0f, 1f));
				}
				// column bolts are thick along most of their length; ground bolts thicker at the base
				float shape = b.Ground ? System.MathF.Pow(1f - t, 0.8f) * MathHelper.Clamp(t * 8f, 0f, 1f) : System.MathF.Pow(System.MathF.Sin(MathHelper.Pi * t), 0.5f);
				float w = b.Thick * widen * shape * bendK;
				var c = Color.White * alpha;
				float u = t * len / 256f;
				strip[2 * i] = new VertexPositionColorTexture(new Vector3(pts[i] + nrm * w, 0f), c, new Vector2(u, 0f));
				strip[2 * i + 1] = new VertexPositionColorTexture(new Vector3(pts[i] - nrm * w, 0f), c, new Vector2(u, 1f));
			}
			return n;
		}

		/// <summary>Draws all bolts as two ribbons each: a wide soft one (colour only, the glow) and a narrow one (white core, coloured body). Closes the batch for the draw and reopens it with the view matrix.</summary>
		void DrawBolts(float k) {
			if (k <= 0f || bolts == null || bolts.Count == 0 || Main.dedServ)
				return;
			boltFx ??= ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/OrbitalBolt", AssetRequestMode.ImmediateLoad);
			boltLine ??= ModContent.Request<Texture2D>("ArcaneSyntax/Assets/FX/BoltLine", AssetRequestMode.ImmediateLoad);
			var fx = boltFx.Value;
			var sb = Main.spriteBatch;
			sb.End();
			var gd = Main.graphics.GraphicsDevice;
			gd.BlendState = BlendState.AlphaBlend;   // the shader outputs light with zero alpha, so it adds
			gd.RasterizerState = RasterizerState.CullNone;
			gd.DepthStencilState = DepthStencilState.None;
			fx.Parameters["uTransform"]?.SetValue(Transform);
			fx.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly * 3f);
			fx.Parameters["uInk"]?.SetValue(Ink.ToVector3());
			fx.Parameters["uLine"]?.SetValue(boltLine.Value);
			int age = Age;
			foreach (var b in bolts) {
				float u = (age - b.Born) / (float)System.Math.Max(1, b.Life);
				// flares in 2 ticks, holds, fades over the last 40% of its life; slight flicker
				float a = k * MathHelper.Clamp((age - b.Born + 1) / 2f, 0f, 1f) * (1f - System.Math.Max(0f, (u - 0.6f) / 0.4f)) * (0.8f + 0.2f * Main.rand.NextFloat());
				if (a <= 0.01f)
					continue;
				fx.Parameters["uAlongTiles"]?.SetValue(1f);
				// glow: twice as wide, colour only
				int pairs = BuildBolt(b, 2.4f, a * 0.55f);
				fx.Parameters["uWhite"]?.SetValue(0f);
				fx.Parameters["uGain"]?.SetValue(1.2f);
				foreach (var pass in fx.CurrentTechnique.Passes) {
					pass.Apply();
					gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, strip, 0, pairs * 2 - 2);
				}
				// body: white core above a threshold
				pairs = BuildBolt(b, 1f, a);
				fx.Parameters["uWhite"]?.SetValue(1f);
				fx.Parameters["uGain"]?.SetValue(2f);
				foreach (var pass in fx.CurrentTechnique.Passes) {
					pass.Apply();
					gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, strip, 0, pairs * 2 - 2);
				}
			}
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
		}

		/// <summary>Focus dimming: everything farther than <see cref="FocusDistance"/> px horizontally from the column darkens slightly, with a soft transition.</summary>
		void DrawFocus(float k) {
			if (k <= 0f)
				return;
			var shade = Color.Black * (FocusShade * k);
			float top = Main.screenPosition.Y - 400f, bottom = Main.screenPosition.Y + Main.screenHeight / Main.GameViewMatrix.Zoom.Y + 400f;
			float cx = ground.X;
			for (int side = -1; side <= 1; side += 2) {
				float edge = cx + side * FocusDistance;
				// transition: full shade at the outer edge, zero toward the column
				Strokes.Side(edge, top, bottom, -side, FocusFeather, shade, 1f, 1f);
				// beyond that, flat shade to the screen edge
				float far = side > 0 ? edge : edge - 5000f;
				Main.EntitySpriteDraw(Strokes.Pixel, new Vector2(far, top) - Main.screenPosition, null, shade, 0f, Vector2.Zero,
					new Vector2(5000f, bottom - top), SpriteEffects.None, 0f);
			}
		}

		/// <summary>Focus dimming: distance from the column where it starts, transition width and shade strength.</summary>
		const float FocusDistance = 1000f, FocusFeather = 450f, FocusShade = 0.35f;

		public override void Unload() {
			beam = null;
			noise = null;
			pourStrands = null;
			boltLine = null;
			boltFx = null;
			pulseTicks.Clear();
		}
	}
}
