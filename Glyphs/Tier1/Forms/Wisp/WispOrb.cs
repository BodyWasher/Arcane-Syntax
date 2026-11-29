using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier1.Forms.Wisp
{
	/// <summary>
	/// Wisp bolt: a spell bolt that is slow, lives 4 s and steers toward the cursor while the owner holds the button (soft velocity turn, no teleport).
	/// </summary>
	public class WispOrb : SpellBolt
	{
		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.timeLeft = 240;
		}

		/// <summary>Drawn 2.5 times thicker than a normal bolt; the particle tail is the same.</summary>
		protected override float DrawScale => 2.5f;

		/// <summary>
		/// Goes out with a flash: spark rays in all directions (some white), fine dust and a soft chime.
		/// </summary>
		public override void OnKill(int timeLeft) {
			var ink = Ink;
			float w = Width;
			for (int i = 0; i < 14; i++) {
				var v = Main.rand.NextVector2Unit() * Main.rand.NextFloat(3f, 7f) * w;
				Core.Visuals.InkSparks.Spawn(Projectile.Center, v, i % 3 == 0 ? Color.White : ink, 1.3f, Core.Visuals.InkSparks.Motion.Float);
			}
			for (int i = 0; i < 8; i++) {
				Core.Visuals.InkSparks.Spawn(Projectile.Center, Main.rand.NextVector2Circular(1.2f, 1.2f), Color.Lerp(ink, Color.White, 0.5f), 0.8f, Core.Visuals.InkSparks.Motion.Float);
			}
			SoundEngine.PlaySound(SoundID.Item25 with { Volume = 0.35f, Pitch = 0.3f, MaxInstances = 3 }, Projectile.Center);
		}

		/// <summary>Extend: the wisp lives 2 s longer per Extend.</summary>
		protected override void OnExtend(int count) => Projectile.timeLeft += 120 * count;

		protected override void Steer() {
			if (Projectile.owner != Main.myPlayer)
				return;
			var owner = Main.player[Projectile.owner];
			if (!owner.controlUseItem)
				return;
			var desired = (Main.MouseWorld - Projectile.Center).SafeNormalize(Projectile.velocity) * WispForm.Speed * SpeedMultiplier;
			Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, 0.08f);
			if (Main.GameUpdateCount % 10 == 0)
				Projectile.netUpdate = true;
		}
	}
}
