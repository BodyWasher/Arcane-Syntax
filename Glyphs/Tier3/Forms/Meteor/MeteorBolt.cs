using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Forms.Meteor
{
	/// <summary>
	/// Falls from above through blocks down to the cursor height (ai[2] is its world Y) with a fire tail.
	/// Twice as wide as a normal bolt; 2 steps per tick so it does not skip blocks.
	/// </summary>
	public class MeteorBolt : SpellBolt
	{
		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.extraUpdates = 1;
			Projectile.timeLeft = 240;
			Projectile.tileCollide = false;
		}

		protected override int BaseSize => 40;

		/// <summary>Drawn 5x thicker than a normal bolt.</summary>
		protected override float DrawScale => 5f;

		/// <summary>Narrow Split fan: meteors land almost at one point, otherwise they would miss.</summary>
		protected override float FanSpread => 0.05f;

		/// <summary>
		/// Blocks are met by a 16 px box at the centre: the wide body (40 px, +50% per Radius) touched the ground with its bottom
		/// edge and burst several tiles up in the air.
		/// </summary>
		public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac) {
			width = height = 16;
			return true;
		}

		protected override void Steer() {
			if (!PhaseAugment)
				Projectile.tileCollide = Projectile.ai[2] <= 0f || Projectile.Center.Y >= Projectile.ai[2] - 16f;
		}

		protected override void Trail(Color ink) {
			base.Trail(ink);
			if (Main.rand.NextBool(2)) {
				var d = Dust.NewDustPerfect(Projectile.Center, DustID.Torch, -Projectile.velocity * 0.2f + Main.rand.NextVector2Circular(1f, 1f), 0, default, 1.6f * DustSize);
				d.noGravity = true;
			}
		}
	}
}
