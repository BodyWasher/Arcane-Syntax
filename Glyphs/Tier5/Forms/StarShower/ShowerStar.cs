using System.Collections.Generic;
using System.IO;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Forms.StarShower
{
	/// <summary>
	/// A Star Shower star: waits its turn in the volley (ai[2] ticks), appears <see cref="Distance"/> px up and to the side
	/// of the cursor, and flies very fast in a straight line through the cursor point and as far again beyond, through
	/// blocks. Runs the chain on every creature on its path (once per star); a miss does nothing.
	/// Drawn as the vanilla falling star in a white silhouette (<c>WhiteFlash.fx</c>) with a white glow and a glowing trail
	/// in the spell colour (<see cref="Ribbons"/>); not through the pixel layer, so the star and its glow stay aligned.
	/// ai[0] = angle from vertical (rad, negative is left), ai[1] = 24-bit RGB colour, ai[2] = delay. The cursor is in extra AI.
	/// </summary>
	public class ShowerStar : ModProjectile
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.FallingStar}";

		const float Distance = 900f;      // from the spawn point to the cursor; as far again beyond
		const float StepSpeed = 15f;      // px per update; 3 updates per tick (about 45 px/tick)
		const int Updates = 3;
		const float HitWidth = 24f;       // x(1 + 0.5 per Radius)
		const int TrailLength = 22;       // trail points (per update)

		static Asset<Effect> white;

		SpellCast cast;
		Vector2 aim;
		float speedMul = 1f, widthMul = 1f;
		float traveled;
		bool shown;
		HashSet<int> struck;
		List<Vector2> trail;

		Vector2 Dir => new Vector2(-System.MathF.Sin(Projectile.ai[0]), System.MathF.Cos(Projectile.ai[0]));   // downward; a negative angle comes from the left

		Color Ink {
			get {
				int rgb = (int)Projectile.ai[1];
				return new Color((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
			}
		}

		public static void Spawn(SpellCast cast, Vector2 aim, float angle, float delay, GlyphStats stats) {
			var ink = cast.Spell.Ink;
			int id = Projectile.NewProjectile(cast.Source, aim, Vector2.Zero, ModContent.ProjectileType<ShowerStar>(), 0, 0f,
				cast.Caster.whoAmI, angle, (ink.R << 16) | (ink.G << 8) | ink.B, delay);
			if (Main.projectile[id].ModProjectile is ShowerStar s) {
				s.cast = cast.Fork();
				s.aim = aim;
				s.speedMul = 1f + 0.5f * stats.Speed;
				s.widthMul = 1f + 0.5f * stats.Radius;
				s.Projectile.Center = aim - s.Dir * Distance;
				Core.Net.SpellNet.SyncProjectile(s.Projectile);   // the cursor and speed travel in extra AI
			}
		}

		public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2400;

		public override void SetDefaults() {
			Projectile.width = 14;
			Projectile.height = 14;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.extraUpdates = Updates - 1;
			Projectile.timeLeft = 900;
		}

		public override bool ShouldUpdatePosition() => false;

		byte sentStyle;   // the material for the other clients

		public override void SendExtraAI(BinaryWriter writer) {
			writer.WriteVector2(aim);
			writer.Write(speedMul);
			writer.Write((byte)(cast?.Spell.Style ?? (InkStyle)sentStyle));
		}

		public override void ReceiveExtraAI(BinaryReader reader) {
			aim = reader.ReadVector2();
			speedMul = reader.ReadSingle();
			sentStyle = reader.ReadByte();
		}

		public override void AI() {
			struck ??= new HashSet<int>();
			trail ??= new List<Vector2>();
			// volley delay counts updates, 3 per tick
			if (Projectile.ai[2] > 0f) {
				Projectile.ai[2] -= 1f / Updates;
				if (aim != Vector2.Zero)
					Projectile.Center = aim - Dir * Distance;
				return;
			}
			if (!shown) {
				shown = true;
				if (aim == Vector2.Zero)
					aim = Projectile.Center + Dir * Distance;
				Projectile.Center = aim - Dir * Distance;
				if (!Main.dedServ)
					SoundEngine.PlaySound(SoundID.Item9 with { Pitch = 0.3f + Main.rand.NextFloat(0.3f), Volume = 0.45f, MaxInstances = 6 }, aim);
			}
			UpdateMotes();
			if (done) {
				// the star has arrived: the trail shrinks and particles burn out, then the projectile goes
				if (trail.Count > 0)
					trail.RemoveAt(trail.Count - 1);
				if (trail.Count == 0 && (motes == null || motes.Count == 0))
					Projectile.Kill();
				return;
			}
			var from = Projectile.Center;
			var step = Dir * StepSpeed * speedMul;
			Projectile.Center += step;
			traveled += step.Length();
			Common.PlantCutter.Line(Projectile, from, Projectile.Center, HitWidth * widthMul);
			Projectile.rotation += 0.35f;
			trail.Insert(0, Projectile.Center);
			if (trail.Count > TrailLength)
				trail.RemoveAt(trail.Count - 1);
			Lighting.AddLight(Projectile.Center, Ink.ToVector3() * 0.8f);
			// the trail drops small spell-coloured particles (a chance per update)
			if (!Main.dedServ && Main.rand.NextBool(2))
				AddMote(Projectile.Center - step * Main.rand.NextFloat() + Main.rand.NextVector2Circular(6f, 6f),
					Main.rand.NextVector2Circular(0.6f, 0.6f) + Dir * Main.rand.NextFloat(0.3f, 1.2f), Main.rand.NextFloat(20f, 40f),
					Main.rand.NextFloat(1f, 2.2f), Color.Lerp(Ink, Color.White, Main.rand.NextFloat(0.35f)), 0.96f);

			if (Projectile.owner == Main.myPlayer && cast != null) {
				float width = HitWidth * widthMul;
				foreach (var npc in Main.ActiveNPCs) {
					if (struck.Contains(npc.whoAmI) || !SpellCast.CanTarget(npc))
						continue;
					float _ = 0f;
					if (!Collision.CheckAABBvLineCollision(npc.TopLeft, npc.Size, from, Projectile.Center, width, ref _))
						continue;
					struck.Add(npc.whoAmI);
					cast.HitNPC(npc);
					using (Core.Net.FxMirror.Record())
						Spark(npc.Center);
				}
			}
			if (traveled >= Distance * 2f)
				done = true;
		}

		/// <summary>Hit burst: a few spell-coloured particles of varied size and distance.</summary>
		void Spark(Vector2 at) {
			if (Main.dedServ)
				return;
			int count = Main.rand.Next(7, 12);
			for (int i = 0; i < count; i++) {
				float far = Main.rand.NextFloat();
				var vel = Dir.RotatedByRandom(1.1f) * MathHelper.Lerp(1.5f, 10f, far * far) + Main.rand.NextVector2Circular(1f, 1f);
				AddMote(at, vel, Main.rand.NextFloat(14f, 32f), Main.rand.NextFloat(1.2f, 3.4f),
					Main.rand.NextBool(3) ? Color.White : Color.Lerp(Ink, Color.White, Main.rand.NextFloat(0.3f)), 0.9f);
			}
			// heavy ink pixels fly along the star's path
			InkPixels.Burst(at, 22, 9f, cast?.Spell.Style ?? (InkStyle)sentStyle, Ink, Dir, 1.8f, 38, big: true);
		}

		// ---------------- particles (own; they outlive the star until they burn out)

		struct Mote
		{
			public Vector2 Pos, Vel;
			public float Age, Life, Size, Drag;
			public Color Color;
		}

		List<Mote> motes;
		bool done;

		void AddMote(Vector2 at, Vector2 vel, float life, float size, Color color, float drag) {
			motes ??= new List<Mote>();
			if (motes.Count < 160)
				motes.Add(new Mote { Pos = at, Vel = vel, Life = life, Size = size, Color = color, Drag = drag });
		}

		/// <summary>AI runs 3 times per tick, so particles move a third of a step at a time.</summary>
		void UpdateMotes() {
			if (motes == null)
				return;
			const float dt = 1f / Updates;
			for (int i = motes.Count - 1; i >= 0; i--) {
				var m = motes[i];
				m.Age += dt;
				if (m.Age >= m.Life) {
					motes.RemoveAt(i);
					continue;
				}
				m.Pos += m.Vel * dt;
				m.Vel *= 1f - (1f - m.Drag) * dt;
				motes[i] = m;
			}
		}

		void DrawMotes() {
			if (motes == null)
				return;
			foreach (var m in motes) {
				float u = m.Age / m.Life;
				float fade = u < 0.1f ? u / 0.1f : 1f - (u - 0.1f) / 0.9f;
				float speed = m.Vel.Length();
				if (speed > 2f)
					PearlInk.Streak(m.Pos - m.Vel, m.Vel.ToRotation(), speed * 1.6f + m.Size * 2f, m.Size * 1.3f, m.Color * (0.8f * fade));
				SoftGlow.Draw(m.Pos, Color.Lerp(m.Color, Color.White, 0.3f) * fade, m.Size * 1.3f);
			}
		}

		public override bool PreDraw(ref Color lightColor) {
			if (!shown || trail == null)
				return false;
			var ink = Ink;
			// spell-coloured trail: thick at the star, thinning fast to a thread at the tail
			Ribbons.Draw(trail, t => 30f * System.MathF.Pow(1f - t, 2.2f), ink, 1f, Main.GlobalTimeWrappedHourly * 6f, 3.6f);
			DrawMotes();
			if (done)
				return false;
			var c = Projectile.Center;
			SoftGlow.Draw(c, ink * 0.6f, 51f);
			SoftGlow.Draw(c, Color.White * 0.8f, 24f);
			// the vanilla star as a white silhouette
			white ??= ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/WhiteFlash", AssetRequestMode.ImmediateLoad);
			var fx = white.Value;
			fx.Parameters["uWhite"]?.SetValue(1f);
			Main.instance.LoadProjectile(ProjectileID.FallingStar);
			var tex = TextureAssets.Projectile[ProjectileID.FallingStar].Value;
			var sb = Main.spriteBatch;
			sb.End();
			sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, fx, Main.GameViewMatrix.TransformationMatrix);
			sb.Draw(tex, c - Main.screenPosition, null, Color.White, Projectile.rotation, tex.Size() / 2f, 1.5f, SpriteEffects.None, 0f);
			sb.End();
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			return false;
		}

		public override void Unload() => white = null;
	}
}
