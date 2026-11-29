using System.Collections.Generic;
using System.IO;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Common
{
	/// <summary>
	/// Shared bolt of the flying forms (Projectile, Wisp, Laser, Spores). Hits are computed on the owner only (other clients just see it fly);
	/// effects deal the damage, the bolt has none. Each bolt holds its own copy of the cast (<see cref="SpellCast.Fork"/>), so its late (Fuse) stage changes damage for that bolt only.
	/// </summary>
	public class SpellBolt : ModProjectile
	{
		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.WoodenArrowFriendly}";

		/// <summary>Radius: the bolt is 50% wider per Radius.</summary>
		public const float WidthPerRadius = 0.5f;

		/// <summary>Bounce: 3 bounces off walls per Bounce.</summary>
		public const int BouncesEach = 3;

		/// <summary>Pierce: 2 targets through per Pierce.</summary>
		public const int PierceEach = 2;

		/// <summary>Split: a fan (twice as many bolts per Split) and its angle step.</summary>
		public const float SplitSpread = 0.22f;

		/// <summary>Fan angle step of this bolt (Meteor is narrow, otherwise it would miss).</summary>
		protected virtual float FanSpread => SplitSpread;

		/// <summary>Accelerate: +50% speed per level (same lifetime, so also farther).</summary>
		public const float SpeedPerAccelerate = 0.5f;

		/// <summary>Homing: target search range in tiles and turn per tick (per level).</summary>
		public const float HomingRangeTiles = 25f;
		public const float HomingTurn = 0.07f;

		/// <summary>All augments of flying forms (for the forms' AcceptedAugments).</summary>
		public const AugmentStat FlyingAugments = AugmentStat.Split | AugmentStat.Pierce | AugmentStat.Radius | AugmentStat.Bounce
			| AugmentStat.Homing | AugmentStat.Speed | AugmentStat.Phase | AugmentStat.Shatter
			| AugmentStat.Ricochet | AugmentStat.Fuse;

		/// <summary>Ricochet: after a hit the bolt flies to the next enemy this many times per bolt (within <see cref="RicochetRangeTiles"/>).</summary>
		public const int RicochetEach = 2;
		public const float RicochetRangeTiles = 30f;

		/// <summary>Fuse: after this many ticks of flight the form augments placed after it take effect.</summary>
		public const int LateStageTicks = 40;

		/// <summary>
		/// Shatter: a shard hits for 55% and carries the whole chain. Each further Shatter adds 2 shards (3 / 5 / 7) and shards weaken by x0.6 per extra: 55% / 33% / 20%.
		/// Totals 1.65 / 1.65 / 1.4, so a repeat widens the fan against crowds rather than adding single-target damage.
		/// </summary>
		public const float ShatterDamage = 0.55f;
		public const float ShatterFalloff = 0.6f;
		public const float ShatterSpread = 0.7f;
		/// <summary>A homing shard may hit the parent's target only after this many ticks (it scatters first).</summary>
		public const int ShardReturnDelay = 15;
		/// <summary>Damage of a homing shard against the parent's target (fraction of the shard's damage).</summary>
		public const float ShardReturnDamage = 0.5f;

		/// <summary>Number of shards for <paramref name="shatter"/> Shatter glyphs.</summary>
		public static int ShardsFor(int shatter) => 1 + 2 * System.Math.Clamp(shatter, 1, 3);

		/// <summary>Damage of each shard for <paramref name="shatter"/> Shatter glyphs.</summary>
		public static float ShardDamageFor(int shatter) => ShatterDamage * (float)System.Math.Pow(ShatterFalloff, System.Math.Clamp(shatter, 1, 3) - 1);

		protected SpellCast cast;
		int pierceLeft;
		int bouncesLeft;
		int radius;   // Radius count already on the bolt
		int homing;
		int speed;   // Accelerate count on the bolt
		int shatter;   // Shatter: bursts into shards on impact
		int ricochetLeft;
		GlyphStats lateStats;   // augments after Fuse
		int fuseLeft;   // ticks until the late stage (0: none or already done)
		bool phase;
		// Phase + a block effect with the cursor on a block: the bolt pops on that block
		float phaseStopLeft;
		Vector2 phaseStopAt;
		bool phaseStopped;
		int sinceBounce = int.MaxValue;   // updates since the last bounce: the tail is no longer than the path travelled
		// Each bolt owns its collection: tML clones ModProjectile shallowly, so a field initializer would share one dictionary among all bolts
		// (after the first hit a target would stay "already hit" forever). Key: creature, value: hit tick (for repeat hits, see RehitCooldown).
		Dictionary<int, uint> hit;
		// Tile columns where the bolt already caught a non-solid block (trunk): one tree, one hit.
		HashSet<int> caughtColumns;
		// Homing shard: the parent's targets; they take returnCast (half strength) and not before parentDelay ticks.
		HashSet<int> parentTargets;
		int parentDelay;
		SpellCast returnCast;

		/// <summary>
		/// Colour is stored in ai[0] (synced to other clients) as 24-bit RGB: a float holds integers up to 2^24 exactly, while the full PackedValue with alpha lost the red channel.
		/// </summary>
		protected Color Ink {
			get {
				int rgb = (int)Projectile.ai[0];
				return new Color((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
			}
		}

		/// <summary>Spell material (caster only: other clients use Arcane, which only affects particles).</summary>
		protected Core.Visuals.InkStyle Style => cast?.Spell.Style ?? (Core.Visuals.InkStyle)style;

		byte style;   // the material for the other clients (extra AI)

		/// <summary>How many times wider than normal (ai[1], synced).</summary>
		protected float Width => Projectile.ai[1] <= 0f ? 1f : Projectile.ai[1];

		/// <summary>
		/// Trail particle size: grows with width but at most x1.6, otherwise big bolts get fat, long-lived particles.
		/// A big bolt scatters more particles over its body instead (<see cref="DustMore"/>).
		/// </summary>
		protected float DustSize => System.Math.Min(Width, 1.6f);

		/// <summary>
		/// Halo (SoftGlow) multiplier from width: grows slower than the width (power 0.6) so the glow does not blow up into a white blot.
		/// </summary>
		protected float GlowWidth => System.MathF.Pow(Width, 0.6f);

		/// <summary>How many times more particles a wide bolt emits (at most 5).</summary>
		protected int DustMore => System.Math.Clamp((int)System.MathF.Round(Width / DustSize), 1, 5);

		static float Pack(Color c) => (c.R << 16) | (c.G << 8) | c.B;

		/// <summary>
		/// Fire the form's bolts: a fan of 1 + 2 per Split. The damage price of Split and Radius is in <see cref="SpellCast.DamageScale"/>. Called from the form's Cast.
		/// </summary>
		public static List<SpellBolt> Fire<T>(SpellCast cast, Vector2 from, Vector2 velocity) where T : SpellBolt {
			var stats = Prepare(cast);
			var bolts = Fan(cast, from, velocity, GlyphStats.SplitParts(stats.Split), ModContent.ProjectileType<T>());
			foreach (var bolt in bolts) {
				bolt.Begin(cast, stats);
				bolt.ArmFuse(cast.Spell.FormLateStats);
			}
			return bolts;
		}

		/// <summary>
		/// Prepare a cast of a flying form that fires its bolts itself (Spores, in a ring): sets InFlight and the damage price, returns the form augments.
		/// Each bolt is then a <see cref="Spawn{T}"/> call.
		/// </summary>
		public static GlyphStats Prepare(SpellCast cast) {
			var stats = cast.Spell.FormStats;
			cast.InFlight = true;
			cast.DamageScale *= stats.SpreadPenalty;
			return stats;
		}

		/// <summary>One bolt of the form with the form's augments (the form handles Split itself).</summary>
		public static T Spawn<T>(SpellCast cast, Vector2 from, Vector2 velocity, GlyphStats stats) where T : SpellBolt {
			T result = null;
			foreach (var bolt in Fan(cast, from, velocity, 1, ModContent.ProjectileType<T>())) {
				bolt.Begin(cast, stats);
				bolt.ArmFuse(cast.Spell.FormLateStats);
				result = bolt as T;
			}
			return result;
		}

		static List<SpellBolt> Fan(SpellCast cast, Vector2 from, Vector2 velocity, int count, int type) {
			var bolts = new List<SpellBolt>();
			for (int i = 0; i < count; i++) {
				float spread = ProjectileLoader.GetProjectile(type) is SpellBolt template ? template.FanSpread : SplitSpread;
				float angle = (i - (count - 1) / 2f) * spread;
				int id = Projectile.NewProjectile(cast.Source, from, velocity.RotatedBy(angle), type, 0, 0f, cast.Caster.whoAmI);
				if (Main.projectile[id].ModProjectile is SpellBolt bolt)
					bolts.Add(bolt);
			}
			return bolts;
		}

		void Begin(SpellCast spellCast, GlyphStats stats) {
			cast = spellCast.Fork();
			hit = new Dictionary<int, uint>();
			pierceLeft = BasePierce;
			homing = BaseHoming;
			caughtColumns = new HashSet<int>();
			Projectile.ai[0] = Pack(spellCast.Spell.Ink);
			style = (byte)spellCast.Spell.Style;
			Apply(stats);
			AimPhaseStop(spellCast);
			Core.Net.SpellNet.SyncProjectile(Projectile);
		}

		/// <summary>
		/// A Phase bolt in a spell with a block effect (Dig etc.), cursor on a solid block: the bolt flies through walls exactly the distance to the cursor and pops there,
		/// digging the block under it (like Starsong). Without a block under the cursor it flies normally. The Split fan pops at the same distance.
		/// </summary>
		void AimPhaseStop(SpellCast spellCast) {
			if (!phase || !TriggersAtEnd)
				return;
			bool digs = false;
			foreach (var e in spellCast.Spell.Effects)
				if ((e.Glyph.Targets & SpellTarget.Tile) != 0)
					digs = true;
			var tile = spellCast.Aim.ToTileCoordinates();
			if (!digs || !WorldGen.InWorld(tile.X, tile.Y) || !Main.tile[tile].HasTile || !Main.tileSolid[Main.tile[tile].TileType])
				return;
			phaseStopAt = spellCast.Aim;
			phaseStopLeft = System.Math.Max(1f, Vector2.Distance(Projectile.Center, spellCast.Aim));
		}

		/// <summary>Pierce, Bounce, Radius (size), Homing, Accelerate, Phase; Split is done by <see cref="Fan"/>.</summary>
		void Apply(GlyphStats stats) {
			pierceLeft += PierceEach * stats.Pierce;
			bouncesLeft += BouncesEach * stats.Bounce;
			homing += stats.Homing;
			shatter += stats.Shatter;
			ricochetLeft += RicochetEach * stats.Ricochet;
			if (stats.Speed > 0) {
				speed += stats.Speed;
				Projectile.velocity *= 1f + SpeedPerAccelerate * stats.Speed;
			}
			if (stats.Phase > 0) {
				phase = true;
				Projectile.tileCollide = false;
			}
			if (stats.Duration > 0)
				OnExtend(stats.Duration);
			radius += stats.Radius;
			if (stats.Radius > 0) {
				float width = 1f + WidthPerRadius * radius;
				Projectile.ai[1] = width;
				var center = Projectile.Center;
				Projectile.width = Projectile.height = (int)(BaseSize * width);
				Projectile.Center = center;
			}
		}

		/// <summary>Arm the Fuse: the augments <paramref name="late"/> take effect after <see cref="LateStageTicks"/> ticks of flight.</summary>
		void ArmFuse(GlyphStats late) {
			if (late.IsEmpty)
				return;
			lateStats = late;
			fuseLeft = LateStageTicks;
		}

		/// <summary>
		/// Fuse burned down: the late form augments apply. Split fans the bolt out at once (each part with its own cast copy and damage price); the others (Radius, Accelerate, Homing,
		/// Pierce, Bounce, Shatter, Phase, Ricochet, Extend) apply to this bolt and all its parts. Damage prices are as usual: Split 70% (25% with Homing), Radius -25%, Homing -10%. No visuals of its own.
		/// </summary>
		void Ignite() {
			var late = lateStats;
			lateStats = default;
			bool homes = homing > 0 || late.Homing > 0 || cast.Spell.FormStats.SelfHoming;
			float split = late.Split <= 0 ? 1f : homes ? GlyphStats.SplitDamageHoming : System.MathF.Pow(GlyphStats.SplitDamage, late.Split - late.SplitII);
			float scale = split * System.MathF.Pow(GlyphStats.RadiusDamage, late.Radius - late.RadiusII) * System.MathF.Pow(GlyphStats.HomingDamage, late.Homing);
			var rest = late;
			rest.Split = rest.SplitII = 0;
			int parts = GlyphStats.SplitParts(late.Split);
			cast.DamageScale *= scale;
			var spawned = new List<SpellBolt>();
			if (parts > 1) {
				float spread = FanSpread;
				var v = Projectile.velocity;
				for (int i = 0; i < parts; i++) {
					float angle = (i - (parts - 1) / 2f) * spread;
					if (i == 0) {
						Projectile.velocity = v.RotatedBy(angle);
						continue;
					}
					foreach (var bolt in Fan(cast, Projectile.Center, v.RotatedBy(angle), 1, Projectile.type)) {
						bolt.CopyFrom(this);
						spawned.Add(bolt);
					}
				}
			}
			Apply(rest);
			foreach (var bolt in spawned) {
				bolt.Apply(rest);
				Core.Net.SpellNet.SyncProjectile(bolt.Projectile);
			}
			Core.Net.SpellNet.SyncProjectile(Projectile);
		}

		/// <summary>A Fuse part: same flight state as the parent, own cast copy and hit list.</summary>
		void CopyFrom(SpellBolt src) {
			cast = src.cast.Fork();
			hit = new Dictionary<int, uint>(src.hit);
			caughtColumns = new HashSet<int>();
			pierceLeft = src.pierceLeft;
			bouncesLeft = src.bouncesLeft;
			radius = src.radius;
			homing = src.homing;
			speed = src.speed;
			style = src.style;
			shatter = src.shatter;
			ricochetLeft = src.ricochetLeft;
			phase = src.phase;
			Projectile.tileCollide = src.Projectile.tileCollide;
			Projectile.ai[0] = src.Projectile.ai[0];
			Projectile.ai[1] = src.Projectile.ai[1];
			Projectile.ai[2] = src.Projectile.ai[2];
			Projectile.timeLeft = src.Projectile.timeLeft;
			var center = Projectile.Center;
			Projectile.width = src.Projectile.width;
			Projectile.height = src.Projectile.height;
			Projectile.Center = center;
			Projectile.netUpdate = true;
		}

		/// <summary>
		/// Ricochet: after a hit the bolt turns to the nearest enemy it has not hit (within <see cref="RicochetRangeTiles"/>) without spending Pierce, with rings (<see cref="RicochetRing"/>) at the turn.
		/// False if there is nowhere to fly.
		/// </summary>
		bool TryRicochet(NPC from) {
			if (ricochetLeft <= 0)
				return false;
			NPC best = null;
			float bestDist = RicochetRangeTiles * 16f;
			foreach (var npc in Main.ActiveNPCs) {
				if (npc == from || !CanStillHit(npc))
					continue;
				float d = Vector2.Distance(npc.Center, Projectile.Center);
				if (d < bestDist) {
					bestDist = d;
					best = npc;
				}
			}
			if (best == null)
				return false;
			ricochetLeft--;
			float speed = System.Math.Max(Projectile.velocity.Length(), 8f);
			var dir = (best.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
			Projectile.velocity = dir * speed;
			Projectile.netUpdate = true;
			Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<RicochetRing>(),
				0, 0f, Projectile.owner, dir.ToRotation(), Projectile.ai[0]);
			SoundEngine.PlaySound(SoundID.Item10 with { Pitch = 0.5f, Volume = 0.5f, MaxInstances = 4 }, Projectile.Center);
			return true;
		}

		/// <summary>
		/// Whether the bolt touches a target. Default: the bolt's hitbox; Flamethrower hits with a growing cloud around a small hitbox (which stays small for block collisions, like the vanilla flame).
		/// </summary>
		protected virtual bool Touches(Rectangle target) => Projectile.Hitbox.Intersects(target);

		/// <summary>Hitbox side without Radius.</summary>
		protected virtual int BaseSize => 10;

		/// <summary>How many times larger the bolt is drawn (Meteor: 2), not counting Radius.</summary>
		protected virtual float DrawScale => 1f;

		/// <summary>Radius count on the bolt (Orbit reads it as the circle width).</summary>
		protected int RadiusCount => radius;

		/// <summary>The form's built-in Homing (Spirit steers itself).</summary>
		protected virtual int BaseHoming => 0;

		/// <summary>Free pierce of the form (Stream pierces one target itself).</summary>
		protected virtual int BasePierce => 0;

		/// <summary>Ticks before the same creature can be hit again; 0: never (Orbit hits repeatedly).</summary>
		protected virtual int RehitCooldown => 0;

		/// <summary>
		/// Speed multiplier from Accelerate. Forms that set their own speed (Wisp steers to the cursor, Boomerang flies back) multiply by it, otherwise Accelerate would be lost.
		/// </summary>
		protected float SpeedMultiplier => 1f + SpeedPerAccelerate * speed;

		/// <summary>Accelerate count goes to the other clients: forms that steer by it (Boomerang's return) fly the same there.</summary>
		public override void SendExtraAI(BinaryWriter writer) {
			writer.Write((byte)System.Math.Clamp(speed, 0, 255));
			writer.Write(style);
		}

		public override void ReceiveExtraAI(BinaryReader reader) {
			speed = reader.ReadByte();
			style = reader.ReadByte();
		}

		/// <summary>The bolt has the Phase augment.</summary>
		protected bool PhaseAugment => phase;

		/// <summary>The bolt passes through blocks (Phase or the form itself, like Orbit).</summary>
		protected bool Phasing => phase || !Projectile.tileCollide;

		public override void SetDefaults() {
			Projectile.width = BaseSize;
			Projectile.height = BaseSize;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
			Projectile.timeLeft = 210;   // ~120 tiles at Projectile speed
			Projectile.penetrate = -1;
			Projectile.DamageType = DamageClass.Magic;
		}

		/// <summary>Flight control (subclasses: Wisp steers to the cursor). Called at the start of every tick.</summary>
		protected virtual void Steer() { }

		public override void AI() {
			if (sinceBounce < int.MaxValue)
				sinceBounce++;
			Steer();
			if (!Projectile.active)
				return;   // the form removed the bolt itself (Boomerang came back, Orbit's owner died)
			var ink = Ink;
			Lighting.AddLight(Projectile.Center, ink.ToVector3() * 0.7f * DustSize);
			Trail(ink);
			// wide bolt: extra trails over the whole body; shift the center for the call, particles keep normal size
			for (int k = 1; k < DustMore; k++) {
				var keep = Projectile.position;
				Projectile.position += Main.rand.NextVector2Circular(Projectile.width * 0.4f, Projectile.height * 0.4f);
				Trail(ink);
				Projectile.position = keep;
			}
			Projectile.rotation = Projectile.velocity.ToRotation();

			if (Projectile.owner != Main.myPlayer || cast == null || hit == null)
				return;
			if (phaseStopLeft > 0f) {
				phaseStopLeft -= Projectile.velocity.Length();
				if (phaseStopLeft <= 0f) {
					phaseStopped = true;
					EndFlight();
					Projectile.Kill();
					return;
				}
			}
			// timers once per tick, not on every extra update (Laser has 8 per tick)
			bool tick = Projectile.numUpdates <= 0;
			if (tick && parentDelay > 0)
				parentDelay--;
			if (tick && homing > 0)
				Home();
			if (tick && fuseLeft > 0 && --fuseLeft == 0)
				Ignite();
			if (cast.Spell.HitsAllies && HitAlly())
				return;
			uint now = Main.GameUpdateCount;
			foreach (var npc in Main.ActiveNPCs) {
				if (!SpellCast.CanTarget(npc) || !Touches(npc.Hitbox))
					continue;
				if (hit.TryGetValue(npc.whoAmI, out uint when) && (RehitCooldown <= 0 || now - when < RehitCooldown))
					continue;
				bool parents = parentTargets != null && parentTargets.Contains(npc.whoAmI);
				if (parents && parentDelay > 0)
					continue;
				hit[npc.whoAmI] = now;
				(parents ? returnCast : cast).HitNPC(npc);
				OnStrike(npc);
				OwnerBurst(10);
				ShatterNow(Projectile.velocity);
				if (TryRicochet(npc))
					return;   // turned to the next target: Pierce is not spent
				if (pierceLeft-- <= 0) {
					OnLastHit();
					return;
				}
			}
			if (!Phasing)
				CatchPassThroughTile();
			if (Projectile.active && Projectile.timeLeft <= 1)
				EndFlight();
		}

		/// <summary>
		/// Whether the bolt triggers where its flight ended (lifetime, Shard stopped). Otherwise a shot into the sky wasted mana: point effects (Explosion, Starfall, Light, Water) did not fire.
		/// Boomerang: no, it returns to the player.
		/// </summary>
		protected virtual bool TriggersAtEnd => true;

		bool spent;

		/// <summary>Where the bolt triggers at the end of flight (Starsong: exactly under the cursor, no spread).</summary>
		protected virtual Vector2 EndPoint => Projectile.Center;

		/// <summary>
		/// End of flight: trigger once at the end point (owner only). If it burst inside a block it hits the block, not the air: this is how Phase bolts dig (Starsong, Phase).
		/// </summary>
		protected void EndFlight() {
			if (spent || !TriggersAtEnd || Projectile.owner != Main.myPlayer || cast == null)
				return;
			spent = true;
			// burst at the Phase cursor: exactly on the block under it (a bolt step may have skipped its edge)
			var at = phaseStopped && Vector2.Distance(Projectile.Center, phaseStopAt) < 24f ? phaseStopAt : EndPoint;
			var tile = at.ToTileCoordinates();
			if (WorldGen.InWorld(tile.X, tile.Y) && Main.tile[tile].HasTile && Main.tileSolid[Main.tile[tile].TileType])
				cast.HitTile(tile);
			else
				cast.HitPoint(at);
			OwnerBurst(10);
		}

		/// <summary>
		/// Hit on another player (buff carry). The key in the hit list is the player index with an offset so it never clashes with creatures. True if the bolt went out.
		/// </summary>
		bool HitAlly() {
			foreach (var p in Main.ActivePlayers) {
				if (p.whoAmI == Projectile.owner || p.dead || !cast.Reaches(p) || !Touches(p.Hitbox) || hit.ContainsKey(AllyKey + p.whoAmI))
					continue;
				hit[AllyKey + p.whoAmI] = Main.GameUpdateCount;
				cast.HitPlayer(p);
				OwnerBurst(10);
				if (pierceLeft-- <= 0) {
					OnLastHit();
					return true;
				}
			}
			return false;
		}

		const int AllyKey = 100000;

		/// <summary>Pierce ran out. Normally the bolt goes out; Boomerang flies back instead.</summary>
		protected virtual void OnLastHit() => Projectile.Kill();

		/// <summary>Forget one creature so it can be hit again (Spirit returns to its first target).</summary>
		protected void ForgetHit(int npcIndex) => hit?.Remove(npcIndex);

		/// <summary>Add pass-through hits (Spirit saves one for its return).</summary>
		protected void GrantPierce(int count) => pierceLeft += count;

		/// <summary>The bolt hit a creature (before the Pierce check). Owner only.</summary>
		protected virtual void OnStrike(NPC npc) { }

		/// <summary>Target Homing turns to instead of the nearest-target search (Spirit: back to its first target).</summary>
		protected virtual NPC ForcedTarget => null;

		/// <summary>
		/// Whether this creature can still be hit: not hit yet (or cooldown passed), and a homing shard's parent target only after <see cref="ShardReturnDelay"/>. Used for steering of self-homing forms (Nebula).
		/// </summary>
		protected bool CanStillHit(NPC npc) {
			if (!SpellCast.CanTarget(npc) || (hit != null && hit.ContainsKey(npc.whoAmI) && RehitCooldown <= 0))
				return false;
			return parentTargets == null || parentDelay <= 0 || !parentTargets.Contains(npc.whoAmI);
		}

		/// <summary>Homing: soft turn toward the nearest target that can still be hit. Speed is kept.</summary>
		void Home() {
			NPC forced = ForcedTarget;
			NPC best = forced;
			float bestDist = HomingRangeTiles * 16f;
			foreach (var npc in Main.ActiveNPCs) {
				if (forced != null)
					break;
				if (!CanStillHit(npc))
					continue;
				float d = Vector2.Distance(npc.Center, Projectile.Center);
				if (d < bestDist) {
					bestDist = d;
					best = npc;
				}
			}
			if (best == null)
				return;
			float speed = Projectile.velocity.Length();
			var desired = (best.Center - Projectile.Center).SafeNormalize(Projectile.velocity) * speed;
			Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, MathHelper.Clamp(HomingTurn * homing, 0f, 1f)).SafeNormalize(desired) * speed;
			if (Main.GameUpdateCount % 10 == 0)
				Projectile.netUpdate = true;
		}

		/// <summary>
		/// The bolt flies through non-solid blocks (tree trunks). If the effect catches them (Fell) it is a block hit; without Pierce the bolt goes out on it, with Pierce it flies on to the next tree.
		/// </summary>
		void CatchPassThroughTile() {
			var p = Projectile.Center.ToTileCoordinates();
			if (!WorldGen.InWorld(p.X, p.Y, 2) || caughtColumns.Contains(p.X))
				return;
			var tile = Main.tile[p.X, p.Y];
			if (!tile.HasTile || WorldGen.SolidOrSlopedTile(p.X, p.Y) || !cast.CatchesTile(tile))
				return;
			// neighbour columns too: trunks have branches and roots to the side
			caughtColumns.Add(p.X - 1);
			caughtColumns.Add(p.X);
			caughtColumns.Add(p.X + 1);
			cast.HitTile(p);
			OwnerBurst(10);
			if (pierceLeft-- <= 0)
				Projectile.Kill();
		}

		public override bool OnTileCollide(Vector2 oldVelocity) {
			if (TryBounce(oldVelocity))
				return false;
			ImpactTile(oldVelocity);
			return true;
		}

		/// <summary>
		/// How many updates back the tail can be drawn by velocity: at most <paramref name="wanted"/> and not past the last bounce.
		/// The tail is drawn back along the current velocity, which is reversed after a bounce, so without this it would reach into the wall.
		/// </summary>
		protected float TailUpdates(float wanted) => sinceBounce == int.MaxValue ? wanted : System.Math.Min(wanted, sinceBounce);

		/// <summary>
		/// Extend on a flying form: a form with a lifetime lives longer (Wisp flies longer, Spores hang longer, Shards hang and hit after stopping). Other forms do not accept it.
		/// <paramref name="count"/> is the number of Extends.
		/// </summary>
		protected virtual void OnExtend(int count) { }

		/// <summary>Bounce off a wall if bounces are left.</summary>
		protected bool TryBounce(Vector2 oldVelocity) {
			if (bouncesLeft > 0) {
				bouncesLeft--;
				if (Projectile.velocity.X != oldVelocity.X)
					Projectile.velocity.X = -oldVelocity.X;
				if (Projectile.velocity.Y != oldVelocity.Y)
					Projectile.velocity.Y = -oldVelocity.Y;
				sinceBounce = 0;
				Burst(4);
				SoundEngine.PlaySound(SoundID.Item10, Projectile.Center);
				return true;
			}
			return false;
		}

		/// <summary>
		/// Shatter: shards of the same look fan out ahead (reflected off a wall), each carrying the whole chain (<see cref="ShardsFor"/>, <see cref="ShardDamageFor"/>); they do not shatter again and do not hit what the parent hit. Once per bolt.
		/// Homing shards (Homing after Shatter, <see cref="CompiledSpell.ShardsHome"/>, or a self-homing form: Nebula, Spirit) steer like the parent and after <see cref="ShardReturnDelay"/> may return to its target for <see cref="ShardReturnDamage"/>: without homing Shatter is for crowds, with it also for a single target.
		/// </summary>
		void ShatterNow(Vector2 direction) {
			if (shatter <= 0 || cast == null || Projectile.owner != Main.myPlayer)
				return;
			int count = ShardsFor(shatter);
			var split = cast.Fork();
			split.DamageScale *= ShardDamageFor(shatter);
			shatter = 0;
			float speed = System.Math.Max(6f, Projectile.velocity.Length());
			var dir = direction.SafeNormalize(Vector2.UnitX);
			// more shards fan wider, but the step between them is smaller
			float step = ShatterSpread * 2f / (count - 1);
			bool homingShards = cast.Spell.ShardsHome || cast.Spell.FormStats.SelfHoming;
			SpellCast back = null;
			if (homingShards) {
				back = split.Fork();
				back.DamageScale *= ShardReturnDamage;
			}
			for (int i = 0; i < count; i++) {
				float angle = (i - (count - 1) / 2f) * step;
				foreach (var bolt in Fan(split, Projectile.Center, dir.RotatedBy(angle) * speed, 1, Projectile.type)) {
					bolt.Begin(split, default);
					bolt.Projectile.ai[2] = Projectile.ai[2];
					if (homingShards) {
						bolt.parentTargets = new HashSet<int>(hit.Keys);
						bolt.parentDelay = ShardReturnDelay;
						bolt.returnCast = back;
						if (cast.Spell.ShardsHome)
							bolt.homing = System.Math.Max(bolt.homing, homing);
					}
					else
						bolt.hit = new Dictionary<int, uint>(hit);
				}
			}
		}

		/// <summary>
		/// Shatter for a form without its own bolt (Slash): from the hit point ordinary shard bolts fan out along <paramref name="direction"/> (<see cref="ShardsFor"/> of them at <see cref="ShardDamageFor"/>),
		/// each with the chain, skipping <paramref name="skipNpc"/>. They do not shatter. Owner only.
		/// </summary>
		public static void ShardsFrom(SpellCast cast, Vector2 at, Vector2 direction, int shatter, int skipNpc) {
			if (shatter <= 0 || cast == null || cast.Caster.whoAmI != Main.myPlayer)
				return;
			int count = ShardsFor(shatter);
			var split = cast.Fork();
			split.DamageScale *= ShardDamageFor(shatter);
			split.InFlight = true;
			var dir = direction.SafeNormalize(Vector2.UnitX);
			float step = ShatterSpread * 2f / (count - 1);
			for (int i = 0; i < count; i++) {
				float angle = (i - (count - 1) / 2f) * step;
				foreach (var bolt in Fan(split, at, dir.RotatedBy(angle) * 9f, 1, ModContent.ProjectileType<SpellBolt>())) {
					bolt.Begin(split, default);
					if (skipNpc >= 0)
						bolt.hit[skipNpc] = Main.GameUpdateCount;
				}
			}
		}

		/// <summary>Block hit (or the point in front of it), with particles. The bolt does not go out.</summary>
		protected void ImpactTile(Vector2 oldVelocity) {
			if (Projectile.owner == Main.myPlayer && cast != null) {
				var tile = FindTile(oldVelocity);
				if (tile.HasValue)
					cast.HitTile(tile.Value);
				else
					cast.HitPoint(Projectile.Center);
			}
			Burst(12);
			// off a wall the shards fly reflected
			var reflect = new Vector2(Projectile.velocity.X != oldVelocity.X ? -oldVelocity.X : oldVelocity.X,
				Projectile.velocity.Y != oldVelocity.Y ? -oldVelocity.Y : oldVelocity.Y);
			ShatterNow(reflect);
		}

		/// <summary>
		/// The block the bolt hit: a solid block in the hitbox shifted by a flight step, nearest to the hit point. At an angle the bolt grazes a block with its edge, and a search strictly along the flight line missed it.
		/// </summary>
		Point? FindTile(Vector2 velocity) {
			var box = Projectile.Hitbox;
			box.Offset((int)velocity.X, (int)velocity.Y);
			box.Inflate(2, 2);
			var impact = Projectile.Center + velocity;
			Point? best = null;
			float bestDist = float.MaxValue;
			for (int x = box.Left / 16; x <= box.Right / 16; x++)
				for (int y = box.Top / 16; y <= box.Bottom / 16; y++) {
					if (!WorldGen.InWorld(x, y) || !WorldGen.SolidOrSlopedTile(x, y))
						continue;
					float d = Vector2.DistanceSquared(new Vector2(x * 16 + 8, y * 16 + 8), impact);
					if (d < bestDist) {
						bestDist = d;
						best = new Point(x, y);
					}
				}
			return best;
		}

		/// <summary>Particles behind the bolt every tick (subclasses: Laser has a thin trail, Spores pollen).</summary>
		protected virtual void Trail(Color ink) {
			// the trail uses our own sparks, not vanilla dust: vanilla dust refuses new particles under mass casts and the trail vanished
			for (int i = 0; i < 3; i++)
				Core.Visuals.InkSparks.Spawn(Projectile.Center - Projectile.velocity * (i / 3f), Main.rand.NextVector2Circular(0.7f, 0.7f) * DustSize, ink, 1.4f * DustSize);
			// ink pixels drop from the path each tick: light, crust, sparks
			int shed = Main.rand.Next(1, 3) + (int)(Width - 1f);
			Core.Visuals.InkPixels.Shed(Projectile.Center - Projectile.velocity, Projectile.Center, Projectile.velocity * 0.4f, shed, Style, ink, 26);
			// bright core
			Core.Visuals.InkSparks.Spawn(Projectile.Center, Vector2.Zero, Color.Lerp(ink, Color.White, 0.6f), 0.9f * DustSize);
		}

		/// <summary>
		/// Where the hit burst flies: by default against the flight; zero: all directions like an explosion (Spores); velocity: through the target like shattered crystal (Shards).
		/// </summary>
		protected virtual Vector2 BurstDirection => -Projectile.velocity;

		/// <summary>A burst from a hit only the owner computes: the other clients get it through <see cref="Core.Net.FxMirror"/>.</summary>
		void OwnerBurst(int count) {
			using (Core.Net.FxMirror.Record())
				Burst(count);
		}

		protected void Burst(int count) {
			var ink = Ink;
			// ink pixels splash against the flight; ink sparks on top
			if (count >= 8)
				Core.Visuals.InkPixels.Burst(Projectile.Center, (int)(count * 3 * Width), 7f, Style, ink, BurstDirection, 2.4f, 32);
			for (int i = 0; i < count; i++)
				Core.Visuals.InkSparks.Spawn(Projectile.Center, Main.rand.NextVector2Circular(3f, 3f) * Width, ink, 1.3f);
		}

		public override bool PreDraw(ref Color lightColor) {
			var ink = Ink;
			float w = GlowWidth * DrawScale;
			// several fading glows behind plus a bright core (after a bounce: not into the wall)
			for (int i = (int)TailUpdates(3f); i >= 1; i--)
				SoftGlow.Draw(Projectile.Center - Projectile.velocity * i * 0.6f, ink * (0.5f - i * 0.12f), (10f - i) * w);
			SoftGlow.Draw(Projectile.Center, ink, 14f * w);
			SoftGlow.Draw(Projectile.Center, Color.Lerp(ink, Color.White, 0.7f), 6f * w);
			return false;
		}
	}
}
