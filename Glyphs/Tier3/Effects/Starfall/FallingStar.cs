using System.IO;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier3.Effects.Starfall
{
	/// <summary>
	/// Drops from above through the hit point and on to the first surface below it (or <see cref="MaxBelow"/>), hitting everyone on the way and in the landing area.
	/// Above the hit point it ignores blocks so cave ceilings do not stop it. Only the owner computes damage; other clients see the fall.
	/// </summary>
	public class FallingStar : ModProjectile
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.FallingStar}";

		/// <summary>Spawn height: a 1080 px screen plus margin, so at 100% scale the star always starts above the top edge.</summary>
		const float Height = 1200f;

		/// <summary>Fast, like a vanilla falling star: 1200 px in ~0.5 s.</summary>
		const float Speed = 40f;

		/// <summary>How far the star may fall below the hit point without finding a surface (50 tiles).</summary>
		const float MaxBelow = 800f;

		/// <summary>Per-tick check step along the path, so a thin floor is not skipped at 40 px/tick.</summary>
		const float SweepStep = 8f;

		SpellCast cast;
		EffectGlyph effect;
		GlyphStats stats;
		NPC direct;
		System.Collections.Generic.HashSet<int> struck;
		bool landed;

		Vector2 Target => new(Projectile.ai[0], Projectile.ai[1]);

		/// <summary>Spell color (ai[2], 24-bit RGB, synced).</summary>
		Color Ink {
			get {
				int rgb = (int)Projectile.ai[2];
				return rgb == 0 ? new Color(255, 220, 120) : new Color((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
			}
		}

		InkStyle Style => cast?.Spell.Style ?? (InkStyle)sentStyle;

		byte sentStyle = (byte)InkStyle.Holy;   // for the other clients (extra AI); stats.Radius goes too

		public override void SendExtraAI(BinaryWriter writer) {
			writer.Write((byte)Style);
			writer.Write((byte)System.Math.Clamp(stats.Radius, 0, 255));
		}

		public override void ReceiveExtraAI(BinaryReader reader) {
			sentStyle = reader.ReadByte();
			int r = reader.ReadByte();
			if (cast == null)
				stats.Radius = r;
		}

		System.Collections.Generic.List<Vector2> trail;   // created in AI: a field initializer would be shared by all stars
		const int TrailLength = 14;
		static ReLogic.Content.Asset<Effect> white;

		// No cap on stars in flight; crowd damage is limited by the area rule:
		// each creature once per cast (SpellCast.FirstSplash).
		public static void Drop(SpellCast cast, EffectGlyph effect, GlyphStats stats, Vector2 at, NPC direct) {
			int type = ModContent.ProjectileType<FallingStar>();
			var from = at + new Vector2(Main.rand.NextFloat(-80f, 80f), -Height);
			var velocity = (at - from).SafeNormalize(Vector2.UnitY) * Speed;
			var ink = cast.Spell.Ink;
			int id = Projectile.NewProjectile(cast.Source, from, velocity, type, 0, 0f, cast.Caster.whoAmI, at.X, at.Y, (ink.R << 16) | (ink.G << 8) | ink.B);
			if (Main.projectile[id].ModProjectile is FallingStar star) {
				star.cast = cast;
				star.effect = effect;
				star.stats = stats;
				star.direct = direct;
				star.struck = new System.Collections.Generic.HashSet<int>();
				star.Projectile.timeLeft = (int)((Vector2.Distance(from, at) + MaxBelow) / Speed) + 1;
				Core.Net.SpellNet.SyncProjectile(star.Projectile);
			}
		}

		public override void SetDefaults() {
			Projectile.width = 24;
			Projectile.height = 24;
			Projectile.scale = 1.4f;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;   // blocks are checked manually (only below the hit point)
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 60;
		}

		/// <summary>Checks this tick's path in steps: creatures on it are hit; below the hit point the first solid surface (or platform) is the landing spot.</summary>
		public override void PostAI() {
			if (landed)
				return;
			var to = Projectile.Center;
			var from = to - Projectile.velocity;
			int steps = (int)(Projectile.velocity.Length() / SweepStep) + 1;
			for (int i = 1; i <= steps; i++) {
				var at = Vector2.Lerp(from, to, i / (float)steps);
				StrikeAlong(at);
				if (at.Y >= Target.Y && Collision.SolidCollision(at - new Vector2(4f), 8, 8, true)) {
					Land(at);
					return;
				}
			}
		}

		/// <summary>Strike radius: 1.5 tiles + 2 per Radius, both on the way and on landing.</summary>
		float Radius => 16f * (1.5f + 2 * stats.Radius);

		void StrikeAlong(Vector2 at) {
			if (Projectile.owner != Main.myPlayer || cast == null)
				return;
			float radius = Radius;
			foreach (var npc in Main.ActiveNPCs) {
				if (!SpellCast.CanTarget(npc) || struck.Contains(npc.whoAmI) || SpellCast.Reach(npc, at) > radius)
					continue;
				if (npc != direct && !cast.FirstSplash(effect, npc))
					continue;
				struck.Add(npc.whoAmI);
				var by = npc == direct ? cast : cast.Edge();   // edge target: reduced damage
				by.Strike(npc, by.MagicDamage(StarfallEffect.BaseDamage, stats), 4f, npc.Center.X >= at.X ? 1 : -1, effectStats: stats);
			}
		}

		/// <summary>Landed: stand at the impact point and vanish (the blast is in OnKill).</summary>
		void Land(Vector2 at) {
			landed = true;
			Projectile.Center = at;
			Projectile.velocity = Vector2.Zero;
			Projectile.Kill();
		}

		/// <summary>Ribbon trail in the spell color; drops sparks and ink pixels along the way.</summary>
		public override void AI() {
			Projectile.rotation += 0.35f * (Projectile.velocity.X >= 0f ? 1f : -1f);
			Common.PlantCutter.Line(Projectile, Projectile.Center, Projectile.Center + Projectile.velocity, Projectile.width);
			var ink = Ink;
			Lighting.AddLight(Projectile.Center, ink.ToVector3() * 0.9f);
			trail ??= new System.Collections.Generic.List<Vector2>();
			trail.Insert(0, Projectile.Center);
			if (trail.Count > TrailLength)
				trail.RemoveAt(trail.Count - 1);
			if (Main.dedServ)
				return;
			for (int i = 0; i < 2; i++)
				InkSparks.Spawn(Projectile.Center - Projectile.velocity * Main.rand.NextFloat() + Main.rand.NextVector2Circular(8f, 8f), -Projectile.velocity * 0.05f,
					Color.Lerp(ink, Color.White, Main.rand.NextFloat(0.4f)), Main.rand.NextFloat(0.8f, 1.2f));
			InkPixels.Shed(Projectile.Center - Projectile.velocity, Projectile.Center, Projectile.velocity * 0.2f, 3, Style, ink, 30);
		}

		/// <summary>Ground impact: bold pixels fanning up, a pixel burst, sparks and a distortion ring.</summary>
		public override void OnKill(int timeLeft) {
			var at = Projectile.Center;   // where it landed (or where the flight ended)
			SoundEngine.PlaySound(SoundID.Item10, at);
			if (!Main.dedServ) {
				var ink = Ink;
				float k = 1f + 0.5f * stats.Radius;
				InkPixels.Burst(at, (int)(40 * k), 10f * k, Style, ink, -Vector2.UnitY, 2.6f, 42, big: true);
				InkPixels.Burst(at, (int)(70 * k), 7f * k, Style, ink, life: 36);
				for (int i = 0; i < 24; i++)
					InkSparks.Spawn(at, Main.rand.NextVector2Circular(7f, 7f) * k, Main.rand.NextBool(3) ? Color.White : Color.Lerp(ink, Color.White, Main.rand.NextFloat(0.4f)),
						Main.rand.NextFloat(1.1f, 1.6f), InkSparks.Motion.Burst);
				Shockwaves.Add(at, 0f, Radius * 1.6f, 22f, 0.3f, 16);
			}
			if (Projectile.owner != Main.myPlayer || cast == null)
				return;
			float radius = Radius;
			int damage = cast.MagicDamage(StarfallEffect.BaseDamage, stats);
			foreach (var npc in Main.ActiveNPCs) {
				if (!SpellCast.CanTarget(npc) || struck.Contains(npc.whoAmI) || SpellCast.Reach(npc, at) > radius)
					continue;
				if (npc != direct && !cast.FirstSplash(effect, npc))
					continue;
				cast.Strike(npc, npc == direct ? damage : (int)(damage * SpellCast.EdgeDamage), 4f, npc.Center.X >= at.X ? 1 : -1, effectStats: stats);   // edge target: reduced damage
			}
		}

		/// <summary>Ribbon trail and glow in the spell color, white core, vanilla star as a white silhouette (WhiteFlash.fx).</summary>
		public override bool PreDraw(ref Color lightColor) {
			var ink = Ink;
			var c = Projectile.Center;
			// the ribbon head sits where the star is drawn: trail points are written in AI before the 40 px step, so the ribbon
			// lagged a whole step behind the star
			if (trail is { Count: >= 1 }) {
				bool head = trail[0] != c;
				if (head)
					trail.Insert(0, c);
				Ribbons.Draw(trail, t => 22f * System.MathF.Pow(1f - t, 2.2f), ink, 1f, Main.GlobalTimeWrappedHourly * 6f, 3.6f);
				if (head)
					trail.RemoveAt(0);
			}
			SoftGlow.Draw(c, ink * 0.6f, 44f);
			SoftGlow.Draw(c, Color.White * 0.8f, 20f);
			white ??= ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/WhiteFlash", ReLogic.Content.AssetRequestMode.ImmediateLoad);
			var fx = white.Value;
			fx.Parameters["uWhite"]?.SetValue(1f);
			var tex = TextureAssets.Projectile[ProjectileID.FallingStar].Value;
			var sb = Main.spriteBatch;
			sb.End();
			sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, fx, Main.GameViewMatrix.TransformationMatrix);
			sb.Draw(tex, c - Main.screenPosition, null, Color.White, Projectile.rotation, tex.Size() / 2f, 1.3f, SpriteEffects.None, 0f);
			sb.End();
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			return false;
		}

		public override void Unload() => white = null;
	}
}
