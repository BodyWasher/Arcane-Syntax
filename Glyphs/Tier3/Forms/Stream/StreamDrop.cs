using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Forms.Stream
{
	/// <summary>Stream drop: small, arcs under gravity, pierces one target by itself, lives ~2.3 s.</summary>
	public class StreamDrop : SpellBolt
	{
		const float Gravity = 0.2f;
		const float MaxFall = 14f;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.timeLeft = 140;
		}

		protected override int BaseSize => 8;

		protected override int BasePierce => 1;

		protected override void Steer() {
			if (Projectile.velocity.Y < MaxFall)
				Projectile.velocity.Y += Gravity;
		}

		// trail as for Projectile: no own Trail, the shared SpellBolt.Trail is used
	}
}
