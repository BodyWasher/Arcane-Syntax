using System.IO;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Starsong
{
	/// <summary>
	/// Flies along a Catmull-Rom curve (player to target) in <see cref="Steps"/> updates (3 per tick, ~0.5 s; Accelerate is faster) instead of by velocity.
	/// Velocity is set each step as next point minus current, so hits, tail and rotation work as for any bolt. Passes through blocks; triggers at the target at the end.
	/// </summary>
	public class StarsongBolt : SpellBolt
	{
		const float Steps = 90f;

		Vector2 target;
		Vector2 digAt;
		Vector2 arc;
		float step;
		bool aimed;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.extraUpdates = 2;
			Projectile.tileCollide = false;
			Projectile.timeLeft = 120;
		}

		protected override int BaseSize => 40;   // passes through walls, so blocks do not matter

		protected override int BasePierce => 2;

		protected override float DrawScale => 1.4f;

		/// <summary>Where to fly and the arc vector (up and out, two distances long).</summary>
		public void Aim(Vector2 to, Vector2 arcVector, Vector2 dig) {
			target = to;
			digAt = dig;
			arc = arcVector;
			aimed = true;
			Projectile.velocity = PointAt(1f / Steps) - Projectile.Center;
			Core.Net.SpellNet.SyncProjectile(Projectile);
		}

		/// <summary>Block: exactly under the cursor; both stars of a cast pop at one point, the first breaks the block and the second hits empty air (one block per cast). Creatures and point: where the star actually popped.</summary>
		public override void SendExtraAI(BinaryWriter writer) {
			base.SendExtraAI(writer);
			writer.Write(aimed);
			if (!aimed)
				return;
			writer.Write(target.X);
			writer.Write(target.Y);
			writer.Write(arc.X);
			writer.Write(arc.Y);
			writer.Write(digAt.X);
			writer.Write(digAt.Y);
			writer.Write(step);
		}

		public override void ReceiveExtraAI(BinaryReader reader) {
			base.ReceiveExtraAI(reader);
			if (!reader.ReadBoolean())
				return;
			target = new Vector2(reader.ReadSingle(), reader.ReadSingle());
			arc = new Vector2(reader.ReadSingle(), reader.ReadSingle());
			digAt = new Vector2(reader.ReadSingle(), reader.ReadSingle());
			float sent = reader.ReadSingle();
			if (!aimed || sent > step)
				step = sent;
			aimed = true;
		}

		protected override Vector2 EndPoint {
			get {
				var t = digAt.ToTileCoordinates();
				return WorldGen.InWorld(t.X, t.Y) && Main.tile[t].HasTile ? digAt : Projectile.Center;
			}
		}

		Vector2 PointAt(float t) {
			var from = Main.player[Projectile.owner].Center;
			var before = from - arc * 2f;
			var after = target - arc * (1f - t * 3f);
			return Vector2.CatmullRom(before, from, target, after, MathHelper.Clamp(t, 0f, 1f));
		}

		protected override void Steer() {
			if (!aimed)
				return;   // remote clients: flies by the received velocity
			step += SpeedMultiplier;
			if (step >= Steps) {
				Projectile.Center = target;
				EndFlight();
				Projectile.Kill();
				return;
			}
			Projectile.velocity = PointAt((step + SpeedMultiplier) / Steps) - Projectile.Center;
		}

		protected override void Trail(Color ink) {
			if (!Main.rand.NextBool(2))
				return;
			Core.Visuals.InkSparks.Spawn(Projectile.Center + Main.rand.NextVector2Circular(6f, 6f) * Width, -Projectile.velocity * 0.1f, Color.Lerp(ink, Color.White, 0.4f), 1.1f * DustSize, Core.Visuals.InkSparks.Motion.Float);
		}

		static ReLogic.Content.Asset<Microsoft.Xna.Framework.Graphics.Effect> white;

		/// <summary>Glow in the spell color, white core and the vanilla falling star as a white silhouette (WhiteFlash.fx), spinning along the arc.</summary>
		public override bool PreDraw(ref Color lightColor) {
			var c = Projectile.Center;
			float w = Width * DrawScale;
			// smaller than the Star Shower star (x1.5, glow 51 / 24): here x0.8, glow 30 / 13
			SoftGlow.Draw(c, Ink * 0.6f, 30f * w);
			SoftGlow.Draw(c, Color.White * 0.8f, 13f * w);
			white ??= ModContent.Request<Microsoft.Xna.Framework.Graphics.Effect>("ArcaneSyntax/Assets/FX/Shaders/WhiteFlash", ReLogic.Content.AssetRequestMode.ImmediateLoad);
			var fx = white.Value;
			fx.Parameters["uWhite"]?.SetValue(1f);
			Main.instance.LoadProjectile(ProjectileID.FallingStar);
			var tex = Terraria.GameContent.TextureAssets.Projectile[ProjectileID.FallingStar].Value;
			var sb = Main.spriteBatch;
			sb.End();
			sb.Begin(Microsoft.Xna.Framework.Graphics.SpriteSortMode.Immediate, Microsoft.Xna.Framework.Graphics.BlendState.AlphaBlend, Microsoft.Xna.Framework.Graphics.SamplerState.LinearClamp,
				Microsoft.Xna.Framework.Graphics.DepthStencilState.None, Microsoft.Xna.Framework.Graphics.RasterizerState.CullNone, fx, Main.GameViewMatrix.TransformationMatrix);
			sb.Draw(tex, c - Main.screenPosition, null, Color.White, step / Steps * MathHelper.TwoPi * 2f, tex.Size() / 2f, 0.8f * w, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
			sb.End();
			sb.Begin(Microsoft.Xna.Framework.Graphics.SpriteSortMode.Deferred, Microsoft.Xna.Framework.Graphics.BlendState.AlphaBlend, Main.DefaultSamplerState,
				Microsoft.Xna.Framework.Graphics.DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			return false;
		}

		public override void Unload() => white = null;
	}
}
