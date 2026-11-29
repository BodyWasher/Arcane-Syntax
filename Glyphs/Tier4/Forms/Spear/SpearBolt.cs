using System.IO;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Spear
{
	/// <summary>
	/// Flies like Daybreak, sticks into the last hit (or a block) and explodes after <see cref="FuseTicks"/>.
	/// State in ai[2] (synced): 0 flying, creature index + 1 stuck in it, -1 stuck in a block. A stuck spear hits nothing itself; only the owner computes the blast.
	/// </summary>
	public class SpearBolt : SpellBolt
	{
		/// <summary>Ticks until a stuck spear explodes.</summary>
		public const int FuseTicks = 60;

		/// <summary>Updates per tick (extraUpdates + 1): the fast spear steps in small increments so it does not skip mobs.</summary>
		const int UpdatesPerTick = 4;

		/// <summary>Straight flight: 30 ticks (Daybreak ~22), ~75 tiles at 40 px/tick before it starts to fall.</summary>
		const int StraightUpdates = 30 * UpdatesPerTick;

		// then falls with the same per-tick slope as vanilla (per update half as much: twice the updates)
		const float Drag = 0.9975f;
		const float Gravity = 0.075f;

		/// <summary>Blast radius in pixels (3 tiles) and the bonus per Radius.</summary>
		const float BlastRadius = 48f;
		const float BlastPerRadius = 32f;

		int updates;
		int fuse;

		/// <summary>Dissolve after the blast: ticks since the blast (0 = not yet). The spear hits nothing, it fades from tip to shaft.</summary>
		int dissolve;
		const int DissolveTicks = 18;

		/// <summary>Spear length in the world: the art is 143 px from the tip back, times the width.</summary>
		float Length => SpearTip.X * Width;

		Vector2 Dir => angle.ToRotationVector2();
		float angle;
		Vector2 offset;   // where the spear sits relative to the creature's center

		int Stuck => (int)Projectile.ai[2];

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.extraUpdates = UpdatesPerTick - 1;
			Projectile.timeLeft = 150 * UpdatesPerTick;
		}

		protected override int BaseSize => 12;

		protected override void Steer() {
			if (dissolve > 0) {
				Dissolve();
				return;
			}
			if (Stuck != 0) {
				Hold();
				return;
			}
			if (++updates >= StraightUpdates) {
				updates = StraightUpdates;
				Projectile.velocity.X *= Drag;
				Projectile.velocity.Y += Gravity;
			}
			angle = Projectile.velocity.ToRotation();
		}

		/// <summary>Stuck: follows the creature, the fuse ticks, the owner triggers the blast.</summary>
		void Hold() {
			Projectile.velocity = Vector2.Zero;
			if (Stuck > 0) {
				var npc = Main.npc[Stuck - 1];
				if (!npc.active) {
					if (dissolve == 0)
						Blast();
					return;
				}
				Projectile.Center = npc.Center + offset;
				Projectile.gfxOffY = npc.gfxOffY;
			}
			if (Projectile.numUpdates > 0)
				return;   // the fuse ticks once per tick
			if (Main.rand.NextBool(3)) {
				Core.Visuals.InkSparks.Spawn(Projectile.Center, Main.rand.NextVector2Circular(1.5f, 1.5f), Ink, 1.1f, Core.Visuals.InkSparks.Motion.Float);
			}
			if (++fuse >= FuseTicks)
				Blast();
		}

		protected override bool Touches(Rectangle target) => Stuck == 0 && dissolve == 0 && base.Touches(target);

		protected override bool TriggersAtEnd => Stuck == 0 && dissolve == 0;

		NPC lastStruck;

		protected override void OnStrike(NPC npc) => lastStruck = npc;

		/// <summary>Pierce ran out: sticks into the last creature hit (an ally: just vanishes).</summary>
		protected override void OnLastHit() {
			if (lastStruck == null || !lastStruck.active) {
				Projectile.Kill();
				return;
			}
			offset = (Projectile.Center - lastStruck.Center) * 0.6f;
			StickTo(lastStruck.whoAmI + 1);
		}

		public override bool OnTileCollide(Vector2 oldVelocity) {
			if (TryBounce(oldVelocity))
				return false;
			ImpactTile(oldVelocity);
			angle = oldVelocity.ToRotation();
			StickTo(-1);
			return false;
		}

		public override void SendExtraAI(BinaryWriter writer) {
			base.SendExtraAI(writer);
			writer.Write(offset.X);
			writer.Write(offset.Y);
		}

		public override void ReceiveExtraAI(BinaryReader reader) {
			base.ReceiveExtraAI(reader);
			offset = new Vector2(reader.ReadSingle(), reader.ReadSingle());
		}

		void StickTo(int state) {
			Projectile.ai[2] = state;
			Projectile.tileCollide = false;
			Projectile.velocity = Vector2.Zero;
			Projectile.timeLeft = FuseTicks * UpdatesPerTick + 10;
			fuse = 0;
			Projectile.netUpdate = true;
			SoundEngine.PlaySound(SoundID.Item10, Projectile.Center);
		}

		/// <summary>Blast: the whole chain at <see cref="SpearForm.BlastDamage"/> on every creature in the radius.</summary>
		void Blast() {
			if (!Projectile.active)
				return;
			if (Projectile.owner == Main.myPlayer && cast != null) {
				var blast = cast.Fork();
				blast.DamageScale *= SpearForm.BlastDamage / SpearForm.HitDamage;
				float range = BlastRadius + BlastPerRadius * RadiusCount;
				bool any = false;
				foreach (var npc in Main.ActiveNPCs) {
					if (!SpellCast.CanTarget(npc))
						continue;
					var closest = Vector2.Clamp(Projectile.Center, npc.TopLeft, npc.BottomRight);
					if (Vector2.Distance(closest, Projectile.Center) > range)
						continue;
					blast.HitNPC(npc);
					any = true;
				}
				if (!any)
					blast.HitPoint(Projectile.Center);
			}
			SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.7f }, Projectile.Center);
			var ink = Ink;
			for (int i = 0; i < 30; i++) {
				Core.Visuals.InkSparks.Spawn(Projectile.Center, Main.rand.NextVector2Circular(6f, 6f) * Width, Color.Lerp(ink, Color.White, Main.rand.NextFloat(0.5f)), 1.6f, Core.Visuals.InkSparks.Motion.Float);
			}
			BlastVisual(ink);
			dissolve = 1;   // dissolve next; no Kill, the blast already fired
			Projectile.timeLeft = DissolveTicks * UpdatesPerTick + 10;
		}

		/// <summary>Blast along the spear: ink pixels burst from six points along its length, cross sparks flash along the line, small long-lived sparks start rising.</summary>
		void BlastVisual(Color ink) {
			var tip = Projectile.Center;
			var dir = Dir;
			for (int k = 0; k < 6; k++) {
				var at = tip - dir * Length * (k + 0.5f) / 6f;
				InkPixels.Burst(at, (int)(22 * Width), 7f, Style, ink, life: 36);
			}
			for (int i = 0; i < 36; i++) {
				var at = tip - dir * Length * Main.rand.NextFloat();
				InkSparks.Spawn(at, Main.rand.NextVector2Circular(6f, 6f) * Width, Color.Lerp(ink, Color.White, Main.rand.NextFloat(0.5f)), Main.rand.NextFloat(1.1f, 1.6f), InkSparks.Motion.Burst);
			}
			for (int i = 0; i < 14; i++)
				InkSparks.Spawn(tip - dir * Length * Main.rand.NextFloat(), new Vector2(Main.rand.NextFloat(-1f, 1f), -Main.rand.NextFloat(0.3f, 1.2f)),
					Color.Lerp(ink, Color.White, 0.3f), Main.rand.NextFloat(0.6f, 0.9f), InkSparks.Motion.Rise);
		}

		/// <summary>Dissolve: the spear holds on to the target (if alive) and fades from tip to shaft over <see cref="DissolveTicks"/>; pixels fall from the fading edge, small sparks rise from the faded part.</summary>
		void Dissolve() {
			Projectile.velocity = Vector2.Zero;
			if (Stuck > 0 && Main.npc[Stuck - 1] is { active: true } npc) {
				Projectile.Center = npc.Center + offset;
				Projectile.gfxOffY = npc.gfxOffY;
			}
			if (Projectile.numUpdates > 0)
				return;
			if (++dissolve > DissolveTicks) {
				Projectile.active = false;
				return;
			}
			var ink = Ink;
			float t = dissolve / (float)DissolveTicks;
			var tip = Projectile.Center;
			var front = tip - Dir * Length * t;
			InkPixels.Burst(front, (int)(7 * Width), 3.5f, Style, ink, life: 34);
			for (int i = 0; i < 3; i++)
				InkSparks.Spawn(Vector2.Lerp(tip, front, Main.rand.NextFloat()), new Vector2(Main.rand.NextFloat(-0.8f, 0.8f), -Main.rand.NextFloat(0.2f, 1f)),
					Color.Lerp(ink, Color.White, Main.rand.NextFloat(0.2f, 0.6f)), Main.rand.NextFloat(0.5f, 0.85f), InkSparks.Motion.Rise);
			Lighting.AddLight(front, ink.ToVector3() * (1f - t));
		}

		protected override void Trail(Color ink) {
			if (Stuck != 0 || !Main.rand.NextBool(2))
				return;
			Core.Visuals.InkSparks.Spawn(Projectile.Center - Projectile.velocity * 0.5f, -Projectile.velocity * 0.1f, ink, 1.1f * DustSize, Core.Visuals.InkSparks.Motion.Float);
		}

		/// <summary>Grey pixel-art spear (<c>SpearArt.png</c>, 143x29, tip right) tinted in the spell color, like the Slash blade (<see cref="InkSprite"/>). Tip at the projectile center, shaft trailing.</summary>
		const string SpearArt = "ArcaneSyntax/Glyphs/Tier4/Forms/Spear/SpearArt";
		static readonly Vector2 SpearTip = new(142f, 15.5f);

		/// <summary>Glowing spear in the spell color, tip along the flight; when stuck, at the impact angle.</summary>
		public override bool PreDraw(ref Color lightColor) {
			var ink = Ink;
			if (dissolve > 0) {
				DrawDissolve(ink);
				return false;
			}
			float pulse = Stuck != 0 ? 0.7f + 0.3f * (float)System.Math.Sin(fuse * 0.4f) : 0.6f;
			SoftGlow.Draw(Projectile.Center, ink * pulse, 26f * GlowWidth);   // glow at the spearhead
			InkSprite.Draw(SpearArt, Projectile.Center + new Vector2(0f, Projectile.gfxOffY), ink, angle, Width, pivot: SpearTip);
			return false;
		}

		/// <summary>Dissolve overlay: only the part from the shaft to the fading edge remains (the art frame is cropped), white-hot with a strong halo that fades; a flash column along the length and a bright glow at the edge.</summary>
		void DrawDissolve(Color ink) {
			float t = MathHelper.Clamp(dissolve / (float)DissolveTicks, 0f, 1f);
			var tip = Projectile.Center + new Vector2(0f, Projectile.gfxOffY);
			var tail = tip - Dir * Length;
			var front = tip - Dir * Length * t;
			float flash = 1f - t;
			Strokes.Beam(tail, tip, Strokes.Light(Color.Lerp(ink, Color.White, 0.3f), 0.8f * flash), 26f * Width * (0.6f + 0.4f * flash), 12f, 12f);
			Strokes.Beam(tail, tip, Strokes.Light(Color.White, 0.7f * flash * flash), 8f * Width, 8f, 8f);
			int keep = (int)(SpearTip.X * (1f - t));
			if (keep > 1)
				InkSprite.Draw(SpearArt, tip, Color.Lerp(ink, Color.White, 0.5f * flash), angle, Width, alpha: 0.4f + 0.6f * flash, halo: 1.2f * flash + 0.2f, pivot: SpearTip,
					frame: new Rectangle(0, 0, keep, 29));
			SoftGlow.Draw(front, Color.Lerp(ink, Color.White, 0.5f) * flash, 22f * Width);
		}
	}
}
