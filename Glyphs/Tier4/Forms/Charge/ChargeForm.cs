using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier4.Forms.Charge
{
	/// <summary>
	/// Charge: hold to charge for up to 1 s, release to throw one fireball. It grows from a few sparks into a flaming ball:
	/// 100% at once, up to 800% and 2.5x the size at full charge. No new cast while one is charging.
	/// </summary>
	public class ChargeForm : FormGlyph
	{
		public override int Tier => 4;
		public override int ManaCost => 4;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;
		public override int UseTime => 20;
		public override int PlaceholderIcon => ItemID.InfernoFork;
		public override Color InkColor => new(255, 140, 50);
		public override AugmentStat AcceptedAugments => SpellBolt.FlyingAugments;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.InfernoFork);

		public const int FullTicks = 60;
		public const float MaxDamage = 8f;
		public const float MaxSize = 3.5f;
		public const float Speed = 26f;   // launch speed, px per tick (user: twice the old 13)
		/// <summary>Then it speeds up fast: x1.12 per tick up to <see cref="TopSpeed"/> (user: start as now, quickly very fast).</summary>
		public const float Acceleration = 1.12f;
		public const float TopSpeed = 70f;
		public const int HellfireTicks = 180;
		/// <summary>Extra form mana paid at half and at full charge (before the book discount).</summary>
		public const int StepMana = 4;

		public override bool CanCast(SpellCast cast) => !ChargeOrb.Charging(cast.Caster);

		public override void Cast(SpellCast cast) {
			int id = Projectile.NewProjectile(cast.Source, cast.Caster.Center, Vector2.Zero, ModContent.ProjectileType<ChargeOrb>(), 0, 0f, cast.Caster.whoAmI,
				Pack(cast.Spell.Ink), 0f, (float)cast.Spell.Style);
			if (Main.projectile[id].ModProjectile is ChargeOrb orb)
				orb.Arm(cast);
			SoundEngine.PlaySound(SoundID.Item13 with { Pitch = -0.3f, Volume = 0.5f }, cast.Caster.Center);
		}

		internal static float Pack(Color c) => (c.R << 16) | (c.G << 8) | c.B;
	}

	/// <summary>The charging orb in front of the caster: grows while the button is held, throws the fireball on release.</summary>
	public class ChargeOrb : ModProjectile
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.WoodenArrowFriendly}";

		SpellCast cast;
		int heldType;

		/// <summary>Charge 0..1 (ai[1], synced).</summary>
		float Charge => Projectile.ai[1];

		Color Ink {
			get {
				int rgb = (int)Projectile.ai[0];
				return new Color((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
			}
		}

		/// <summary>Particles pulled into the full ball, like Singularity's intake on a smaller radius.</summary>
		struct Mote
		{
			public Vector2 Pos, Vel;
			public int Age;
			public float Size;
			public Color Color;
		}

		System.Collections.Generic.List<Mote> motes;
		const float IntakeRadius = 110f;
		const int MaxMotes = 160;

		public static bool Charging(Player player) {
			foreach (var p in Main.ActiveProjectiles)
				if (p.owner == player.whoAmI && p.ModProjectile is ChargeOrb)
					return true;
			return false;
		}

		public void Arm(SpellCast spellCast) {
			cast = spellCast.Fork();
			heldType = spellCast.Caster.HeldItem.type;
		}

		public override void SetDefaults() {
			Projectile.width = Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 600;
		}

		public override void AI() {
			var owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			float t = Charge;
			var fire = Color.Lerp(Ink, new Color(255, 150, 50), 0.5f);
			Lighting.AddLight(Projectile.Center, fire.ToVector3() * (0.3f + 0.9f * t));
			// the body: a boiling cloud of hot matter fed every tick, tongues rising off its top
			ChargeBall.Feed(Projectile.Center, Vector2.Zero, fire, (InkStyle)(int)Projectile.ai[2], ChargeBall.Radius(t));
			UpdateMotes(t, fire);
			if (Projectile.owner != Main.myPlayer)
				return;
			var dir = (Main.MouseWorld - owner.Center).SafeNormalize(Vector2.UnitX * owner.direction);
			Projectile.Center = owner.Center + dir * (44f + ChargeBall.Radius(t));
			owner.ChangeDir(dir.X >= 0f ? 1 : -1);
			owner.itemTime = owner.itemAnimation = 2;
			// held too long: the ball pops right in front of the caster, the chain on everything around it
			if (Projectile.timeLeft <= 2) {
				Pop();
				Projectile.Kill();
				return;
			}
			if (owner.controlUseItem && owner.HeldItem.type == heldType && cast != null) {
				float next = System.Math.Min(1f, t + 1f / ChargeForm.FullTicks);
				// mana grows with the charge (user): the form's 4 at once, 4 more at half charge, 4 more at full; no mana, no growth
				if ((t < 0.5f && next >= 0.5f) || (t < 1f && next >= 1f)) {
					int extra = System.Math.Max(1, (int)System.Math.Round(ChargeForm.StepMana * (1f - cast.Book.ManaDiscount)));
					if (!owner.CheckMana(extra, pay: true))
						next = t;
					else
						owner.manaRegenDelay = (int)owner.maxRegenDelay;
				}
				Projectile.ai[1] = next;
				if (Projectile.ai[1] >= 1f && t < 1f)
					SoundEngine.PlaySound(SoundID.Item74 with { Volume = 0.5f, Pitch = 0.3f }, Projectile.Center);
				if (Main.GameUpdateCount % 6 == 0)
					Projectile.netUpdate = true;
				return;
			}
			Throw(dir);
			Projectile.Kill();
		}

		void UpdateMotes(float t, Color fire) {
			if (Main.dedServ)
				return;
			motes ??= new System.Collections.Generic.List<Mote>();
			var c = Projectile.Center;
			// at full size particles fade in around the ball and are drawn in with growing acceleration (Singularity's funnel)
			if (t >= 1f)
				for (int i = 0; i < 1 && motes.Count < MaxMotes; i++) {
					var at = c + Main.rand.NextVector2CircularEdge(IntakeRadius, IntakeRadius * 0.8f) * Main.rand.NextFloat(0.6f, 1f);
					var tangent = (c - at).SafeNormalize(Vector2.UnitY).RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(0.3f, 1f);
					motes.Add(new Mote { Pos = at, Vel = tangent, Size = Main.rand.NextFloat(1.2f, 2.4f),
						Color = Main.rand.NextBool(3) ? Color.White : Color.Lerp(fire, Color.Yellow, Main.rand.NextFloat(0.5f)) });
				}
			float core = ChargeBall.Radius(t) * 0.6f;
			for (int i = motes.Count - 1; i >= 0; i--) {
				var m = motes[i];
				m.Age++;
				var to = c - m.Pos;   // the ball moves with the cursor: aim at where it is now
				float d = to.Length();
				var dir = to / System.Math.Max(d, 0.001f);
				float radial = Vector2.Dot(m.Vel, dir) + 0.15f + 0.06f * m.Age;
				var side = (m.Vel - dir * Vector2.Dot(m.Vel, dir)) * 0.86f;
				m.Vel = dir * System.Math.Max(radial, 0f) + side;
				if (d <= core || m.Vel.Length() >= d) {
					motes.RemoveAt(i);
					continue;
				}
				m.Pos += m.Vel;
				motes[i] = m;
			}
		}

		void Throw(Vector2 dir) {
			if (cast == null)
				return;
			float t = Charge;
			cast.DamageScale *= 1f + (ChargeForm.MaxDamage - 1f) * t * t;
			foreach (var bolt in SpellBolt.Fire<Fireball>(cast, Projectile.Center, dir * ChargeForm.Speed / 2f))   // per step: two steps per tick
				(bolt as Fireball)?.Grow(1f + (ChargeForm.MaxSize - 1f) * t);
			SoundEngine.PlaySound(SoundID.Item20 with { Pitch = 0.2f - 0.4f * t, Volume = 0.6f + 0.4f * t }, Projectile.Center);
		}

		/// <summary>Pop radius around the ball: its own size plus this.</summary>
		const float PopRange = 48f;

		/// <summary>The held ball bursts where it is: the whole chain at the charge's damage on every creature within reach.</summary>
		void Pop() {
			float t = Charge;
			var c = Projectile.Center;
			if (cast != null) {
				var blast = cast.Fork();
				blast.DamageScale *= 1f + (ChargeForm.MaxDamage - 1f) * t * t;
				float range = ChargeBall.Radius(t) + PopRange;
				bool any = false;
				foreach (var npc in Main.ActiveNPCs) {
					if (!SpellCast.CanTarget(npc))
						continue;
					if (Vector2.Distance(Vector2.Clamp(c, npc.TopLeft, npc.BottomRight), c) > range)
						continue;
					blast.HitNPC(npc);
					any = true;
				}
				if (!any)
					blast.HitPoint(c);
			}
			SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.6f + 0.4f * t, Pitch = -0.2f }, c);
			var fire = Color.Lerp(Ink, new Color(255, 150, 50), 0.5f);
			var style = (InkStyle)(int)Projectile.ai[2];
			for (int i = 0; i < 8; i++)
				ChargeBall.Feed(c, Main.rand.NextVector2CircularEdge(6f, 6f) * (0.5f + t), fire, style, ChargeBall.Radius(t));
			for (int i = 0; i < 30; i++)
				InkSparks.Spawn(c, Main.rand.NextVector2Circular(7f, 7f), Color.Lerp(fire, Color.White, Main.rand.NextFloat(0.5f)), 1.4f, InkSparks.Motion.Float);
		}

		public override bool PreDraw(ref Color lightColor) {
			float t = Charge;
			var fire = Color.Lerp(Ink, new Color(255, 150, 50), 0.5f);
			if (motes != null)
				foreach (var m in motes) {
					float fade = System.Math.Min(1f, m.Age / 8f);
					float speed = m.Vel.Length();
					if (speed > 1.2f)
						PearlInk.Streak(m.Pos - m.Vel * 1.5f, m.Vel.ToRotation(), System.Math.Min(speed * 2f, 40f) + m.Size * 2f, m.Size * 1.3f, m.Color * (0.8f * fade));
					SoftGlow.Draw(m.Pos, Color.Lerp(m.Color, Color.White, 0.4f) * fade, m.Size * 1.2f);
				}
			ChargeBall.DrawCore(Projectile.Center, fire, ChargeBall.Radius(t));
			return false;
		}
	}

	/// <summary>The thrown fireball: a spell bolt drawn as a flaming ball, its size set by the charge.</summary>
	public class Fireball : SpellBolt
	{
		protected override int BaseSize => 14;

		public override void SetDefaults() {
			base.SetDefaults();
			Projectile.extraUpdates = 1;   // two steps per tick: at top speed a small ball must not skip past a creature
		}

		/// <summary>Speeds up from the launch speed to the top speed (Accelerate scales both).</summary>
		protected override void Steer() {
			if (Projectile.numUpdates != 0)
				return;   // once per tick
			float speed = Projectile.velocity.Length();
			float top = ChargeForm.TopSpeed / 2f * SpeedMultiplier;
			if (speed < top)
				Projectile.velocity *= System.Math.Min(ChargeForm.Acceleration, top / System.Math.Max(speed, 0.01f));
		}
		protected override float DrawScale => 2f;

		public void Grow(float size) {
			Projectile.ai[1] = Width * size;
			var center = Projectile.Center;
			Projectile.width = Projectile.height = (int)(BaseSize * Width);
			Projectile.Center = center;
			Core.Net.SpellNet.SyncProjectile(Projectile);
		}

		/// <summary>Ball radius in flight: the charged size (ai[1] carries it as the bolt width).</summary>
		float BallRadius => ChargeBall.Radius(System.Math.Clamp((Width - 1f) / (ChargeForm.MaxSize - 1f), 0f, 1f));

		/// <summary>Recent positions for the ribbon trail (like Spirit's); created in AI, not in a field initializer.</summary>
		System.Collections.Generic.List<Vector2> trail;
		const int TrailLength = 10;
		static readonly System.Collections.Generic.List<Vector2> drawn = new();

		protected override void Trail(Color ink) {
			if (Projectile.numUpdates != 0)
				return;   // once per tick
			trail ??= new System.Collections.Generic.List<Vector2>();
			trail.Insert(0, Projectile.Center);
			if (trail.Count > TrailLength)
				trail.RemoveAt(trail.Count - 1);
			var fire = Color.Lerp(ink, new Color(255, 150, 50), 0.5f);
			ChargeBall.Feed(Projectile.Center, Projectile.velocity * 2f, fire, Style, BallRadius);
		}

		public override bool PreDraw(ref Color lightColor) {
			var fire = Color.Lerp(Ink, new Color(255, 150, 50), 0.5f);
			float r = BallRadius;
			if (trail is { Count: >= 1 }) {
				// a straight, even ribbon: points every 6 px along the recorded path, so long steps do not kink it
				drawn.Clear();
				drawn.Add(Projectile.Center);
				foreach (var p in trail) {
					var from = drawn[^1];
					float len = Vector2.Distance(from, p);
					int steps = (int)(len / 6f);
					for (int k = 1; k <= steps && drawn.Count < 60; k++)
						drawn.Add(Vector2.Lerp(from, p, k / (float)steps));
				}
				if (drawn.Count >= 2)
					Ribbons.Draw(drawn, t => 1.1f * r * System.MathF.Pow(1f - t, 1.8f), fire, 0.9f, Main.GlobalTimeWrappedHourly * 4f);
			}
			ChargeBall.DrawCore(Projectile.Center, fire, r);
			return false;
		}

		/// <summary>The ball does not just vanish: it smears over the target and sets it on Hellfire.</summary>
		protected override void OnStrike(NPC npc) {
			npc.AddBuff(BuffID.OnFire3, ChargeForm.HellfireTicks);
			Projectile.NewProjectile(Projectile.GetSource_FromThis(), npc.Center, Vector2.Zero, ModContent.ProjectileType<FireSmear>(), 0, 0f, Projectile.owner,
				npc.whoAmI, ChargeForm.Pack(Ink), Projectile.velocity.ToRotation() + MathHelper.Pi + 100f * (int)BallRadius + 10000f * (int)Style);
		}
	}

	/// <summary>
	/// Shared look of the charging ball and the thrown fireball: a body of hot cloud matter (<see cref="FlameClouds"/>) fed
	/// every tick, with tongues licking up off its top, and a dense white-hot core drawn over it.
	/// </summary>
	public static class ChargeBall
	{
		public static float Radius(float charge) => 6f + 26f * charge;

		/// <summary>Feeds the body: puffs inside the ball (they swell and boil) and a few tongues rising off its top. In flight the
		/// puffs are left behind with part of the speed, so the body streams back a little.</summary>
		public static void Feed(Vector2 c, Vector2 velocity, Color fire, InkStyle style, float r) {
			if (Main.dedServ)
				return;
			int n = 1 + (int)(r / 10f);
			for (int i = 0; i < n; i++)
				FlameClouds.Spawn(new FlamePuff {
					Pos = c + Main.rand.NextVector2Circular(r, r) * 0.3f,
					Vel = velocity * 0.85f + Main.rand.NextVector2Circular(0.4f, 0.4f),
					Size = r * Main.rand.NextFloat(0.5f, 0.65f),
					Life = Main.rand.Next(6, 9),
					Grow = 1.1f,
					Drag = 0.8f,
					Ink = fire,
					Style = style,
				});
		}

		/// <summary>The dense core over the cloud body: a tight bright middle and a white-hot centre, no wide haze.</summary>
		public static void DrawCore(Vector2 c, Color fire, float r) {
			float flicker = 0.93f + 0.07f * (float)System.Math.Sin(Main.GlobalTimeWrappedHourly * 31f);
			SoftGlow.Draw(c, Color.Lerp(fire, Color.Yellow, 0.5f) * 0.6f, r * 0.9f);
			SoftGlow.Draw(c, Color.Lerp(Color.White, Color.Yellow, 0.3f) * flicker, r * 0.55f);
			SoftGlow.Draw(c, Color.White, r * 0.32f);
		}
	}

	/// <summary>
	/// The fireball smashing into a creature: its body splats against the near side and is carried on through, coming out of
	/// the creature's back as a fan of hot cloud with sparks. ai[0] the creature, ai[1] packed ink, ai[2] flight angle + pi + 100 x ball radius + 10000 x material.
	/// </summary>
	public class FireSmear : ModProjectile
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.WoodenArrowFriendly}";

		const int Life = 9;

		public override void SetDefaults() {
			Projectile.width = Projectile.height = 8;
			Projectile.friendly = Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.timeLeft = Life;
		}

		NPC Target => Projectile.ai[0] >= 0 && Projectile.ai[0] < Main.maxNPCs && Main.npc[(int)Projectile.ai[0]] is { active: true } n ? n : null;
		float Angle => Projectile.ai[2] % 100f - MathHelper.Pi;
		float BallR => System.Math.Max(6f, System.MathF.Floor(Projectile.ai[2] % 10000f / 100f));
		InkStyle Style => (InkStyle)(int)(Projectile.ai[2] / 10000f);

		Color Fire {
			get {
				int rgb = (int)Projectile.ai[1];
				return Color.Lerp(new Color((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF), new Color(255, 150, 50), 0.5f);
			}
		}

		public override void AI() {
			if (Main.dedServ)
				return;
			var dir = Angle.ToRotationVector2();
			var npc = Target;
			float half = npc != null ? 0.5f * System.Math.Abs(Vector2.Dot(new Vector2(npc.width, npc.height), new Vector2(System.Math.Abs(dir.X), System.Math.Abs(dir.Y)))) : 12f;
			var center = npc?.Center ?? Projectile.Center;
			float r = BallR;
			int into = Life - Projectile.timeLeft;
			var fire = Fire;
			// 0-5: the body flattens against the near side and is pushed through; then it pours out of the back and fans out
			float k = into / (float)Life;
			var at = center + dir * MathHelper.Lerp(-half, half + r * 0.3f, System.Math.Min(1f, k * 2.5f));
			var side = dir.RotatedBy(MathHelper.PiOver2);
			int n = into < 4 ? 2 : 1;
			for (int i = 0; i < n; i++) {
				float spread = Main.rand.NextFloat(-1f, 1f);
				FlameClouds.Spawn(new FlamePuff {
					Pos = at + side * spread * r * 0.6f,
					Vel = dir * Main.rand.NextFloat(2.5f, 5.5f) * (1f - 0.5f * k) + side * spread * Main.rand.NextFloat(1f, 2.5f),
					Size = r * Main.rand.NextFloat(0.3f, 0.45f) * (1f - 0.5f * k),
					Life = Main.rand.Next(8, 12),
					Grow = 1.4f,
					Drag = 0.88f,
					Rise = 0.05f,
					Ink = fire,
					Style = Style,
				});
			}
			if (into == 3)
				for (int i = 0; i < 12; i++)
					InkSparks.Spawn(center + dir * half, dir.RotatedByRandom(0.7f) * Main.rand.NextFloat(3f, 8f), Color.Lerp(fire, Color.White, 0.3f), 1.2f, InkSparks.Motion.Burst);
			Lighting.AddLight(at, fire.ToVector3() * (1f - k));
		}

		public override bool PreDraw(ref Color lightColor) => false;
	}
}
