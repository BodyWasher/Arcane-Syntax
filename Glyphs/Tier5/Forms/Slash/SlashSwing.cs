using System.Collections.Generic;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Forms.Slash
{
	/// <summary>
	/// The Slash blade: plays an attack from the animator clip (<see cref="SlashClip"/>). The blade is free (not in the
	/// hand): the clip sets its position relative to the player, rotation and stretch. The art (SlashBlade.png) has light
	/// pixels for the blade, tinted with the spell colour and glowing, and dark ones (guard, grip) drawn as is.
	/// Hits (owner only, and only if there is a <see cref="SpellCast"/>; the lab's /as slash has none and deals no damage):
	/// during the hit window the clip is sampled in sub-steps along a smoothed arc, and each creature on the blade line
	/// and in the player's line of sight gets the chain once per swing.
	/// Effects: a trail ribbon along the arc with the spell's material shader (<see cref="InkMaterials"/>), built from a
	/// Catmull-Rom curve through the clip poses at whole ticks (keys are every other tick while the blade covers up to 60
	/// degrees per tick); a burst of sparks on each hit; one light screen shake per swing from the first hit; sparks
	/// dripping from the blade after the strike.
	/// </summary>
	public class SlashSwing : ModProjectile
	{
		public override string Texture => "ArcaneSyntax/Glyphs/Tier5/Forms/Slash/SlashBlade";

		/// <summary>Default blade colour: glowing yellow.</summary>
		public static readonly Color DefaultInk = new(255, 214, 70);

		/// <summary>Default art width (the server has no textures).</summary>
		const int ArtWidth = 202;

		/// <summary>Clip ticks the trail spans, and its sampling step.</summary>
		const float TrailTicks = 9f, TrailStep = 0.05f;

		/// <summary>Hit-test sub-steps per tick: the blade covers a large arc in one tick, so it is checked along the way.</summary>
		const int HitSteps = 6;

		/// <summary>Trail and hit run from this fraction of the blade length to the tip (the grip neither hits nor glows).</summary>
		const float InnerAlong = 0.22f;

		/// <summary>Blade thickness for hits (art px across, times stretch).</summary>
		const float HitThickness = 22f;

		/// <summary>Opacity of the blade itself (the trail is separate).</summary>
		public const float BladeOpacity = 0.7f;

		/// <summary>Opacity of the trail.</summary>
		public const float TrailOpacity = 0.8f;

		/// <summary>Size of the whole swing relative to the animator clip (positions and stretch); the clip itself is unchanged, only the in-game scale.</summary>
		public const float Size = 1.04f;

		/// <summary>Clip pose adjusted for <see cref="Size"/> and Radius.</summary>
		SlashClip.Pose Posed(float t) => Scaled(Clip.At(t));

		SlashClip.Pose Scaled(SlashClip.Pose p) {
			float k = Grow;
			p.X *= k;
			p.Y *= k;
			p.Sx *= k;
			p.Sy *= k;
			return p;
		}

		/// <summary>Ticks the trail lives after the strike: it freezes and dissolves as a whole; the projectile lives to the end but the blade is gone.</summary>
		const int Linger = 46;

		/// <summary>Sparks stop dripping from the blade this many ticks before the clip ends.</summary>
		const int DripStopsBeforeEnd = 4;

		static Texture2D baseTex, glowTex;
		static VertexPositionColorTexture[] strip = new VertexPositionColorTexture[512];

		SpellCast cast;
		HashSet<int> struck;
		bool shook;

		Color Ink => Projectile.ai[0] <= 0f ? DefaultInk : new Color((int)Projectile.ai[0] >> 16 & 0xFF, (int)Projectile.ai[0] >> 8 & 0xFF, (int)Projectile.ai[0] & 0xFF);
		/// <summary>ai[1] = angle to the cursor + 10 x material (angle in -pi..pi, material an integer).</summary>
		float Aim => Projectile.ai[1] - 10f * (int)Style;
		InkStyle Style => (InkStyle)(int)System.MathF.Round(Projectile.ai[1] / 10f);

		public static float PackAim(float angle, InkStyle style) => MathHelper.WrapAngle(angle) + 10f * (int)style;
		/// <summary>ai[2] = direction x (attack + 1 + 100 x Radius + 1000 x Phase + 10000 x Split part): the sign is facing, the digits are the clip attack and form augments (visible to all clients).</summary>
		int Dir => Projectile.ai[2] < 0 ? -1 : 1;
		int Packed => (int)System.Math.Abs(Projectile.ai[2]);
		int Attack => Packed % 100 - 1;
		/// <summary>Form Radius (Radius II counts as two): the blade grows by <see cref="GrowPerRadius"/> each.</summary>
		int Radius => Packed / 100 % 10;
		bool Phase => Packed / 1000 % 10 > 0;
		/// <summary>Split part: 0 is the main blade, odd ones are mirrors (arc reflected across the line to the cursor).</summary>
		int Part => Packed / 10000 % 100;
		int Mirror => Part % 2 == 1 ? -1 : 1;

		/// <summary>Pairs of Split parts fan out by this angle.</summary>
		const float PartFan = 0.45f;

		/// <summary>Rotation of a part pair: 0, +fan, -fan, +2 fans...</summary>
		float PartTurn {
			get {
				int pair = Part / 2;
				return pair == 0 ? 0f : (pair + 1) / 2 * PartFan * (pair % 2 == 1 ? 1f : -1f);
			}
		}

		/// <summary>Radius: blade and path grow 25% each (the -25% damage is applied in the form cast).</summary>
		public const float GrowPerRadius = 0.25f;



		float Grow => Size * (1f + GrowPerRadius * Radius) * (drawing ? Look : 1f);

		/// <summary>
		/// <summary>
		/// Per-swing variation, identical on all clients (derived from the projectile id): the whole strike is offset by up
		/// to <see cref="JitterPx"/> (drawing and hit) and the drawn size scales by <see cref="LookMin"/> to
		/// <see cref="LookMax"/> (visual only; hits ignore it).
		/// </summary>
		public const float JitterPx = 14f, LookMin = 0.92f, LookMax = 1.1f;

		float Hash(int salt) {
			uint h = (uint)(Projectile.identity * 747796405 + salt * 2891336453u + Projectile.owner * 277803737);
			h ^= h >> 16;
			h *= 2246822519u;
			h ^= h >> 13;
			return (h & 0xFFFFFF) / (float)0xFFFFFF;
		}

		Vector2 Jitter => (Hash(1) * MathHelper.TwoPi).ToRotationVector2() * (System.MathF.Sqrt(Hash(2)) * JitterPx);
		float Look => MathHelper.Lerp(LookMin, LookMax, Hash(3));

		/// <summary>True while drawing (size with variation), false while computing hits (without it).</summary>
		bool drawing;
		SlashClip Clip => SlashClip.Get(Attack);
		float Tick => Projectile.localAI[0];

		public static float PackDir(int dir, int attack, int radius = 0, bool phase = false, int part = 0) =>
			(dir < 0 ? -1 : 1) * (attack + 1 + 100 * System.Math.Clamp(radius, 0, 9) + (phase ? 1000 : 0) + 10000 * System.Math.Clamp(part, 0, 15));

		public static float Pack(Color c) => (c.R << 16) | (c.G << 8) | c.B;

		/// <summary>Gives the blade the cast it carries (owner only). Without it the swing is a test swing without damage.</summary>
		public void Begin(SpellCast spellCast) {
			cast = spellCast.Fork();
			tileCast = cast.Fork();
			tileCast.SkipTerrain = true;   // terrain is swept over the whole arc instead (see Strike)
			struck = new HashSet<int>();
			tilesHit = new HashSet<Point>();
			swept = new HashSet<Point>();
			shatter = spellCast.Spell.FormStats.Shatter;
			foreach (var e in spellCast.Spell.Effects) {
				hitsTiles |= (e.Glyph.Targets & SpellTarget.Tile) != 0;
				hitsPoint |= (e.Glyph.Targets & SpellTarget.Point) != 0;
				shapesTerrain |= e.Glyph.ShapesTerrain && !spellCast.Spell.Form.Ignores(e.Glyph);
			}
		}

		HashSet<Point> tilesHit, swept;
		SpellCast tileCast;
		int shatter;
		bool hitsTiles, hitsPoint, pointDone, shapesTerrain;

		/// <summary>Max blocks one swing may hit with block effects (Fell...): the blade hits only the first block on the line from the player to the tip and no more than this per swing. Terrain effects (Dig, conversion) sweep the whole arc instead, by area digging.</summary>
		public const int MaxTilesPerSwing = 6;

		public override void SetDefaults() {
			Projectile.width = Projectile.height = 16;
			Projectile.friendly = false;   // the chain deals damage; hits are computed here
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 2;
		}

		Player Owner => Main.player[Projectile.owner];

		static float ReachOf(SlashClip clip) => (Main.dedServ || baseTex == null ? ArtWidth : baseTex.Width) - clip.Pivot.X;

		float Reach => ReachOf(Clip);

		/// <summary>Blade point in the clip pose (facing right, no cursor rotation): along 0 is the pivot, 1 the tip.</summary>
		Vector2 LocalPoint(SlashClip clip, int tick, float along) {
			var p = Scaled(clip.At(tick));
			return new Vector2(p.X, p.Y) + MathHelper.ToRadians(p.Rot).ToRotationVector2() * (ReachOf(clip) * p.Sx * along);
		}

		/// <summary>The same point on a smooth curve through the poses at whole ticks (Catmull-Rom).</summary>
		Vector2 SmoothLocal(float t, float along) {
			var clip = Clip;
			int k = (int)System.MathF.Floor(t);
			float f = t - k;
			int Clamp(int i) => System.Math.Clamp(i, 0, clip.Length);
			return Vector2.CatmullRom(LocalPoint(clip, Clamp(k - 1), along), LocalPoint(clip, Clamp(k), along),
				LocalPoint(clip, Clamp(k + 1), along), LocalPoint(clip, Clamp(k + 2), along), f);
		}

		/// <summary>Local point to world: mirror for facing left, rotation toward the cursor, player centre.</summary>
		Vector2 ToWorld(Vector2 local) {
			local.Y *= Mirror;
			local.X *= Dir;
			return Owner.MountedCenter + Jitter + local.RotatedBy(Turn);
		}

		/// <summary>Rotation of the whole strike: toward the cursor (if the clip says so) plus the Split part fan.</summary>
		float Turn => (Clip.Aim ? (Dir > 0 ? Aim : Aim - MathHelper.Pi) : 0f) + PartTurn;

		Vector2 Smooth(float t, float along) => ToWorld(SmoothLocal(t, along));

		/// <summary>Clip pose in the world: pivot position, angle, and the pose itself (stretch, visibility).</summary>
		(Vector2 at, float angle, SlashClip.Pose pose) World(float t) {
			var p = Posed(t);
			// a mirrored Split part reflects the pose across the facing line; facing left reflects once more in X
			float rot = MathHelper.ToRadians(p.Rot) * Mirror;
			float angle = (Dir > 0 ? rot : MathHelper.Pi - rot) + Turn;
			return (ToWorld(new Vector2(p.X, p.Y)), angle, p);
		}

		public override void AI() {
			var owner = Owner;
			var clip = Clip;
			if (!owner.active || owner.dead || Tick > System.Math.Max(clip.Length, clip.TrailTo + Linger)) {
				Projectile.Kill();
				return;
			}
			Projectile.timeLeft = 2;
			if (Tick > clip.Length) {
				// the blade is done and only the trail remains: leave the player and hand alone
				Projectile.localAI[0]++;
				return;
			}
			var (at, angle, pose) = World(Tick);
			Projectile.Center = at;
			Projectile.rotation = angle;
			owner.direction = Dir;
			owner.heldProj = Projectile.whoAmI;

			if (clip.Hits(Tick)) {
				Strike(clip);
				Lighting.AddLight(Smooth(Tick, 1f), Ink.ToVector3() * 1.1f);
				Lighting.AddLight(Smooth(Tick, 0.6f), Ink.ToVector3() * 0.8f);
			}
			else
				Lighting.AddLight(at + angle.ToRotationVector2() * Reach * System.Math.Abs(pose.Sx) * 0.6f, Ink.ToVector3() * 0.5f);
			Drip(clip, pose);
			Shed(clip, pose);
			Projectile.localAI[0]++;
		}

		/// <summary>Strike: sub-steps along the arc from the previous tick to this one, each creature once per swing.</summary>
		void Strike(SlashClip clip) {
			if (cast == null || Projectile.owner != Main.myPlayer)
				return;
			float from = System.Math.Max(clip.HitFrom, Tick - 1f);
			var owner = Owner;
			for (int s = 1; s <= HitSteps; s++) {
				float t = MathHelper.Lerp(from, Tick, s / (float)HitSteps);
				var a = owner.MountedCenter;   // also hits up close: everything between the player and the tip
				var b = Smooth(t, 1f);
				float width = HitThickness * System.Math.Abs(Posed(t).Sy);
				Common.PlantCutter.Line(Projectile, a, b, width);
				// Dig and biome conversion over the whole arc the blade sweeps, weaker, like an effect Radius
				if (shapesTerrain)
					Common.TerrainSweep.Run(cast, Common.TerrainSweep.Line(a, b, width, swept));
				foreach (var npc in Main.ActiveNPCs) {
					if (struck.Contains(npc.whoAmI) || !SpellCast.CanTarget(npc))
						continue;
					float _ = 0f;
					if (!Collision.CheckAABBvLineCollision(npc.TopLeft, npc.Size, a, b, width, ref _))
						continue;
					if (!Phase && !Collision.CanHitLine(owner.MountedCenter, 1, 1, npc.position, npc.width, npc.height))
						continue;   // cuts through walls only with Phase
					struck.Add(npc.whoAmI);
					// mirror blades of one cast (Split) hit a creature once per swing, or all would hit a close target
					if (!cast.FirstTime(("slash", npc.whoAmI)))
						continue;
					var outward = (npc.Center - owner.MountedCenter).SafeNormalize(Vector2.UnitX * Dir);
					var along = (b - Smooth(t - 0.25f, 1f)).SafeNormalize(outward);
					var sweep = (outward * 0.75f + along * 0.25f).SafeNormalize(outward);   // outward from the player, slightly along the swing
					using (Core.Net.FxMirror.Record())
						Burst(npc, sweep);
					Shake(sweep);
					HitFlash.Flash(npc);
					cast.HitNPC(npc);
					if (shatter > 0)
						SpellBolt.ShardsFrom(cast, npc.Center, sweep, shatter, npc.whoAmI);
				}
				if (hitsTiles && !Phase)
					StrikeTile(a, b);
			}
			// nothing was hit: point effects (Explosion, Light...) fire at the tip at the end of the strike
			if (hitsPoint && !pointDone && Tick >= clip.HitTo && struck.Count == 0 && tilesHit.Count == 0) {
				pointDone = true;
				cast.HitPoint(Smooth(Tick, 1f));
			}
		}

		/// <summary>First block on the line from the player to the tip: a solid one or one the effect accepts (a tree trunk).</summary>
		void StrikeTile(Vector2 from, Vector2 to) {
			if (tilesHit.Count >= MaxTilesPerSwing)
				return;
			float length = Vector2.Distance(from, to);
			var dir = (to - from).SafeNormalize(Vector2.UnitX);
			for (float d = 8f; d <= length; d += 8f) {
				var at = (from + dir * d).ToTileCoordinates();
				if (!WorldGen.InWorld(at.X, at.Y, 2))
					return;
				var tile = Main.tile[at];
				if (!tile.HasTile)
					continue;
				bool solid = Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType];
				if (!solid && !cast.CatchesTile(tile))
					continue;
				if (tilesHit.Add(at))
					tileCast.HitTile(at);
				return;   // the blade does not cut past the first block
			}
		}

		/// <summary>A heavy burst of blade-coloured sparks on a hit creature: mostly along the swing, some in all directions.</summary>
		void Burst(NPC npc, Vector2 sweep) {
			var ink = Ink;
			var light = Color.Lerp(ink, Color.White, 0.5f);
			var at = npc.Center;
			for (int i = 0; i < 26; i++) {
				var v = sweep.RotatedByRandom(0.6f) * Main.rand.NextFloat(3f, 10f);
				Core.Visuals.InkSparks.Spawn(at + Main.rand.NextVector2Circular(npc.width * 0.3f, npc.height * 0.3f), v, Main.rand.NextBool(3) ? light : ink, Main.rand.NextFloat(1.1f, 1.9f), Core.Visuals.InkSparks.Motion.Burst);
			}
			for (int i = 0; i < 12; i++) {
				Core.Visuals.InkSparks.Spawn(at, Main.rand.NextVector2Circular(5f, 5f), light, Main.rand.NextFloat(0.8f, 1.3f), Core.Visuals.InkSparks.Motion.Burst);
			}
			// a few large white flashes at the centre
			for (int i = 0; i < 3; i++) {
				Core.Visuals.InkSparks.Spawn(at, sweep * Main.rand.NextFloat(1f, 3f), Color.White, 2.2f, Core.Visuals.InkSparks.Motion.Burst);
			}
		}

		/// <summary>Light shake: one per swing, from the first hit (a crowd does not stack it).</summary>
		void Shake(Vector2 sweep) {
			if (shook)
				return;
			shook = true;
			Main.instance.CameraModifiers.Add(new PunchCameraModifier(Owner.Center, sweep, 2.5f, 8f, 10, 1000f, "ArcaneSyntax/Slash"));
		}

		/// <summary>Sparks of the blade colour drip from the edge after the strike starts, flickering; they stop on the last clip ticks. Visual only, on all clients.</summary>
		void Drip(SlashClip clip, SlashClip.Pose pose) {
			if (Main.dedServ || Tick < clip.HitFrom || Tick > clip.Length - DripStopsBeforeEnd || pose.Alpha < 0.2f)
				return;
			var ink = Ink;
			int count = Tick <= clip.HitTo ? 3 : 2;
			for (int i = 0; i < count; i++) {
				if (!Main.rand.NextBool(3) && i > 0)
					continue;
				var at = Smooth(Tick, Main.rand.NextFloat(0.4f, 1f));
				Core.Visuals.InkSparks.Spawn(at, new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), Main.rand.NextFloat(0.2f, 1.4f)), Main.rand.NextBool(4) ? Color.Lerp(ink, Color.White, 0.6f) : ink, Main.rand.NextFloat(0.6f, 1.15f), Core.Visuals.InkSparks.Motion.Drip);
			}
		}

		/// <summary>Ink pixels shed from the outer three quarters of the blade during the swing: up to 14 per tick in the hit window and up to 3 outside it, or a swarm would fly off the wind-up and follow-through. The edge speed the pixels inherit is capped at 10 px/tick, since the tip is much faster than a boss blade. Visual only, on all clients.</summary>
		void Shed(SlashClip clip, SlashClip.Pose pose) {
			if (Main.dedServ || Tick < 1f || pose.Alpha < 0.2f)
				return;
			var tip = Smooth(Tick, 1f);
			var vel = tip - Smooth(Tick - 1f, 1f);
			float speed = vel.Length();
			if (speed < 3f || speed > 400f)
				return;
			int n = clip.Hits(Tick) ? (int)System.Math.Min(14f, 4f + speed * 0.25f) : (Main.rand.NextBool(2) ? 1 + (int)System.Math.Min(2f, speed * 0.05f) : 0);
			if (n > 0)
				Core.Visuals.InkPixels.Shed(Smooth(Tick, 0.25f), tip, vel * System.Math.Min(1f, 10f / speed), n, Style, Ink, 34);
		}

		/// <summary>Dark blade layer: how much colour the darkest pixel takes, and how much darker the whole layer is than the colour.</summary>
		const float DarkFloor = 0.25f, DarkInk = 0.6f;

		static void Prepare() {
			if (baseTex != null && !baseTex.IsDisposed)
				return;
			var src = ModContent.Request<Texture2D>("ArcaneSyntax/Glyphs/Tier5/Forms/Slash/SlashBlade", AssetRequestMode.ImmediateLoad).Value;
			var data = new Color[src.Width * src.Height];
			src.GetData(data);
			var dark = new Color[data.Length];
			var light = new Color[data.Length];
			for (int i = 0; i < data.Length; i++) {
				var c = data[i];
				if (c.A == 0)
					continue;
				float lum = (c.R + c.G + c.B) / (3f * 255f);
				// light pixels (blade, highlights) go to the colour layer, dark ones to their own layer, tinted too but much darker;
				// grey is raised from DarkFloor so even the black outline picks up some colour (the animator does the same)
				float t = MathHelper.Clamp((lum - 0.5f) / 0.4f, 0f, 1f);
				byte g = (byte)(lum * 255);
				byte v = (byte)((DarkFloor + (1f - DarkFloor) * lum) * 255);
				dark[i] = new Color(v, v, v) * (1f - t);
				light[i] = new Color(g, g, g) * t;
			}
			baseTex = new Texture2D(Main.graphics.GraphicsDevice, src.Width, src.Height);
			baseTex.SetData(dark);
			glowTex = new Texture2D(Main.graphics.GraphicsDevice, src.Width, src.Height);
			glowTex.SetData(light);
		}

		void DrawBlade(float t, float alpha, bool echo) {
			var (at, angle, p) = World(t);
			alpha *= MathHelper.Clamp(p.Alpha, 0f, 1f) * BladeOpacity;
			if (alpha <= 0.01f)
				return;
			var pivot = Clip.Pivot;
			// negative stretch mirrors; facing left mirrors once more vertically
			var fx = SpriteEffects.None;
			var origin = pivot;
			if (p.Sx < 0) {
				fx |= SpriteEffects.FlipHorizontally;
				origin.X = baseTex.Width - origin.X;
			}
			if ((p.Sy < 0) != (Dir < 0) != (Mirror < 0)) {
				fx |= SpriteEffects.FlipVertically;
				origin.Y = baseTex.Height - origin.Y;
			}
			var scale = new Vector2(System.Math.Abs(p.Sx), System.Math.Abs(p.Sy));
			var pos = at - Main.screenPosition;
			var ink = Ink;
			if (!echo)
				Main.EntitySpriteDraw(baseTex, pos, null, new Color(ink.ToVector3() * DarkInk) * alpha, angle, origin, scale, fx, 0f);
			var lit = Color.Lerp(ink, Color.White, 0.35f);
			Main.EntitySpriteDraw(glowTex, pos, null, lit * alpha, angle, origin, scale, fx, 0f);
			var add = ink * (alpha * 0.55f);
			add.A = 0;
			for (int i = 0; i < 4; i++) {
				var off = (MathHelper.PiOver2 * i).ToRotationVector2() * 2f;
				Main.EntitySpriteDraw(glowTex, pos + off, null, add, angle, origin, scale, fx, 0f);
			}
		}

		/// <summary>Ticks after the strike over which the ribbon head settles, the taper length in ticks from the head, and how much the head ages.</summary>
		const float HeadSettle = 4f, HeadTaperTicks = 2.5f, HeadAge = 0.25f;

		/// <summary>
		/// Trail ribbon over the last <see cref="TrailTicks"/> ticks, only along the strike arc (not the wind-up or return), on a smooth
		/// curve; vertex pairs run from <see cref="InnerAlong"/> to the tip. Drawn after all projectiles
		/// (<see cref="InkMaterials.AfterProjectiles"/>), not with the player.
		/// </summary>
		void DrawTrail() {
			var clip = Clip;
			float clock = System.Math.Max(0f, Tick - 1f);
			float first = clip.TrailFrom;
			float strikeEnd = clip.TrailTo;
			float now = System.Math.Min(clock, strikeEnd);   // after the strike the ribbon freezes...
			float fade = MathHelper.Clamp((clock - strikeEnd) / Linger, 0f, 1f);   // ...and dissolves as a whole
			// a frozen ribbon head would be a straight cut across the whole blade width: after the strike the head ages
			// into a band over HeadSettle ticks and tapers to a point at the tip, like the tail
			float settle = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((clock - strikeEnd) / HeadSettle, 0f, 1f));
			if (fade >= 1f)
				return;
			float end = System.Math.Min(now, strikeEnd);
			float start = System.Math.Max(now - TrailTicks, first);
			if (end - start < TrailStep)
				return;
			// the ribbon width is nearly constant: the clip stretch jumps between keys and the inner edge would wave.
			// Right at the blade it is the true width, further on the largest over the hit window
			float even = 0f;
			for (int k = clip.HitFrom; k <= clip.HitTo; k++)
				even = System.Math.Max(even, System.Math.Abs(Posed(k).Sx));
			even *= Reach * (1.04f - InnerAlong);
			int pairs = System.Math.Min(strip.Length / 2, (int)((end - start) / TrailStep) + 2);
			float length = 0f;
			var prev = SoftTip(end);
			for (int i = 0; i < pairs; i++) {
				// from the head (at the blade) to the tail
				float t = MathHelper.Lerp(end, start, i / (float)(pairs - 1));
				float age = MathHelper.Clamp((now - t) / TrailTicks + settle * HeadAge * (1f - (now - t) / TrailTicks), 0f, 1f);
				var tip = SoftTip(t);
				var real = Smooth(t, InnerAlong);
				var dir = (tip - real).SafeNormalize(Vector2.UnitX);
				float width = MathHelper.Lerp(Vector2.Distance(tip, real), even, MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(age / 0.15f, 0f, 1f)));
				var inner = tip - dir * width;
				length += Vector2.Distance(prev, tip);
				prev = tip;
				// r: taper to a point at the strike start (the tail is not cut square), a: clip visibility
				float taper = MathHelper.Clamp((t - first) / 1.5f, 0f, 1f);
				// g: the same taper at the head, only after the strike (while the blade is on it the head stays wide)
				float head = MathHelper.Lerp(1f, MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((end - t) / HeadTaperTicks, 0f, 1f)), settle);
				var c = new Color(taper, head, 1f, MathHelper.Clamp(Posed(t).Alpha, 0f, 1f) * TrailOpacity);
				strip[i * 2] = new VertexPositionColorTexture(new Vector3(inner, 0f), c, new Vector2(age, 0f));
				strip[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(tip, 0f), c, new Vector2(age, 1f));
			}
			InkMaterials.DrawTrail(strip, pairs, Style, Ink, Projectile.identity * 0.137f % 1f, length, even, narrow: 0.42f, fade: fade);   // the band is the outer 58% of the blade
		}

		/// <summary>Blade tip smoothed once more over neighbouring moments so key kinks leave no corners in the ribbon.</summary>
		Vector2 SoftTip(float t) => (Smooth(t - 0.35f, 1.04f) + Smooth(t, 1.04f) * 2f + Smooth(t + 0.35f, 1.04f)) / 4f;

		internal static void DrawAllTrails() {
			foreach (var p in Main.ActiveProjectiles)
				if (p.ModProjectile is SlashSwing swing) {
					swing.drawing = true;
					swing.DrawTrail();
					swing.drawing = false;
				}
		}

		public override bool PreDraw(ref Color lightColor) {
			drawing = true;
			try {
				return DrawSwing();
			}
			finally {
				drawing = false;
			}
		}

		bool DrawSwing() {
			Prepare();
			float now = Tick - 1f;
			if (now <= Clip.Length)
				DrawBlade(System.Math.Max(0f, now), 1f, echo: false);
			return false;
		}

		internal static void UnloadArt() {
			var a = baseTex;
			var b = glowTex;
			baseTex = glowTex = null;
			if (a != null || b != null)
				Main.QueueMainThreadAction(() => { a?.Dispose(); b?.Dispose(); });
		}
	}

	internal class SlashSwingSystem : ModSystem
	{
		public override void Load() => InkMaterials.AfterProjectiles += SlashSwing.DrawAllTrails;

		public override void Unload() => SlashSwing.UnloadArt();
	}
}
