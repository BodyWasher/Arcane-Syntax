using System;
using System.Linq;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Status;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria.Audio;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Spells
{
	/// <summary>
	/// One cast: who casts what, from which book, and where. The form calls Hit*, which run the effects in turn.
	/// Delay postpones the rest of the chain onto the same target, Echo repeats it (<see cref="FlowEffect"/>).
	/// Lives on the casting client only; a bolt holds a reference until the end of its flight.
	/// </summary>
	public sealed class SpellCast
	{
		public Player Caster { get; }
		public CompiledSpell Spell { get; }
		public BookLimits Book { get; }
		public IEntitySource Source { get; }

		/// <summary>Aim point in the world (the cursor at cast time).</summary>
		public Vector2 Aim { get; }

		public SpellCast(Player caster, CompiledSpell spell, BookLimits book, IEntitySource source, Vector2 aim) {
			Caster = caster;
			Spell = spell;
			Book = book;
			Source = source;
			Aim = aim;
		}

		/// <summary>
		/// The form flies (Projectile, Wisp, Laser...) and hits a tile in flight rather than one picked with the cursor.
		/// Effects may act differently: Fell cuts the hit block, not the tree from its root.
		/// </summary>
		public bool InFlight { get; set; }

		/// <summary>
		/// Damage multiplier from the form: Split and Radius of the form (everything has a price). The form sets it at cast;
		/// Echo, Lightning and Shatter multiply it in their own copy of the cast.
		/// </summary>
		public float DamageScale { get; set; } = 1f;

		/// <summary>Defense ignored by the whole cast (form: Flamethrower 15, like the vanilla flame). Added to the effect's.</summary>
		public int ArmorPenetration { get; set; }

		/// <summary>
		/// A rapid hit (Orbital Strike between full hits): only light effects run (<see cref="EffectGlyph.Rapid"/>), no Lightning jumps;
		/// a flow effect ends the chain (its tail runs on the full hit).
		/// </summary>
		public bool RapidOnly { get; set; }

		/// <summary>
		/// Control and healing are skipped on this hit (Orbital Strike gives them every 30 ticks: otherwise enemies jitter in place
		/// and healing pours 6 times a second).
		/// </summary>
		public bool SkipSlowEffects { get; set; }

		/// <summary>
		/// A wide form digs a shape instead of one block: offsets from the hit block (Singularity: a 13-block diamond,
		/// Orbital Strike: a 5-wide row). Only digging effects (<see cref="EffectGlyph.Digs"/>) read it; others hit the block once. Null: one block.
		/// </summary>
		public Point[] DigShape { get; set; }

		/// <summary>Dig strength of the shape: 1 breaks every block at once; less is area digging, a pickaxe hit with this chance.</summary>
		public float DigShapeChance { get; set; } = 1f;

		/// <summary>
		/// Digging strength of the cast, apart from its damage: 1 breaks a block at once; less is area digging, one pickaxe hit
		/// per block with this chance (<see cref="Glyphs.Common.Mining"/>). Lowered by the spread (Split, Radius, Homing, Economy),
		/// by rapid forms (their per-hit share) and by sweeping forms (Ring, Slash: <see cref="Glyphs.Common.TerrainSweep.Chance"/>).
		/// </summary>
		public float DigChance { get; set; } = 1f;

		/// <summary>Hits skip terrain effects: the form runs them itself over the area it swept (Slash).</summary>
		public bool SkipTerrain { get; set; }

		/// <summary>Strike with terrain effects only (<see cref="EffectGlyph.ShapesTerrain"/>): Orbital Strike between full hits, the Ring's circle.</summary>
		public bool DigOnly { get; set; }

		/// <summary>Lightning branch: a cast that jumped to a neighbour. Branches do not jump further (a discharge would sweep the whole crowd).</summary>
		public bool IsBranch { get; private set; }

		/// <summary>Lightning: damage on jumps.</summary>
		public const float ChainDamage = 0.4f;

		/// <summary>Lightning: jumps per Lightning (for more, add another; each costs twice the mana).</summary>
		public const int JumpsPerChain = 1;

		// Shared by the whole cast and its copies: who each area effect has already touched. See FirstSplash.
		System.Collections.Generic.HashSet<(EffectGlyph, int)> splashed = new();

		/// <summary>
		/// An area effect (Explosion, Starfall) touches each creature with its edge at most once per cast; otherwise Split, Lightning
		/// and area forms would set off an explosion per touched creature, each hitting the whole crowd. The direct target always takes the hit.
		/// </summary>
		public bool FirstSplash(EffectGlyph effect, NPC npc) => splashed.Add((effect, npc.whoAmI));

		/// <summary>Edge damage of an area effect (Explosion, Starfall, Supernova): the direct target 100%, the rest 70%.</summary>
		public const float EdgeDamage = 0.7f;

		/// <summary>Copy of the cast for an edge hit: damage x <see cref="EdgeDamage"/>.</summary>
		public SpellCast Edge() {
			var e = Fork();
			e.DamageScale *= EdgeDamage;
			return e;
		}

		// Shared by the whole cast and its copies: what already ran "once per cast". See FirstTime.
		System.Collections.Generic.HashSet<object> onceKeys = new();

		/// <summary>Whether this is the first time in the cast (also with Split, Lightning and area): Blink teleports once.</summary>
		public bool FirstTime(object key) => onceKeys.Add(key);

		// Shared by the whole cast: counters of how much an effect has done (water cells etc.). See TakeBudget.
		System.Collections.Generic.Dictionary<object, int> budgets = new();

		/// <summary>Takes one unit from the cast's budget (shared by Spores, Split, Lightning). False: the budget is spent.</summary>
		public bool TakeBudget(object key, int max) {
			budgets.TryGetValue(key, out int used);
			if (used >= max)
				return false;
			budgets[key] = used + 1;
			return true;
		}

		/// <summary>Lightning: jump range in tiles.</summary>
		public const int ChainRangeTiles = 10;

		/// <summary>
		/// Copy of the cast with its own damage multiplier: each bolt of a form has its own (a late stage of one bolt
		/// must not cut the damage of the others).
		/// </summary>
		public SpellCast Fork() => new(Caster, Spell, Book, Source, Aim) { InFlight = InFlight, DamageScale = DamageScale, ArmorPenetration = ArmorPenetration, RapidOnly = RapidOnly, SkipSlowEffects = SkipSlowEffects, DigShape = DigShape, DigShapeChance = DigShapeChance, DigOnly = DigOnly, DigChance = DigChance, SkipTerrain = SkipTerrain, IsBranch = IsBranch, splashed = splashed, onceKeys = onceKeys, budgets = budgets };

		/// <summary>Whether any effect catches this non-solid tile (see <see cref="Glyphs.EffectGlyph.CatchesTile"/>).</summary>
		public bool CatchesTile(Tile tile) {
			foreach (var e in Spell.Effects)
				if (e.Glyph.CatchesTile(tile))
					return true;
			return false;
		}

		public void HitNPC(NPC npc) => Hit(SpellHit.At(npc));

		public void HitTile(Point tile) => Hit(SpellHit.At(tile));

		public void HitPoint(Vector2 world) => Hit(SpellHit.At(world));

		public void HitPlayer(Player target) => Hit(SpellHit.At(target));

		/// <summary>Form hit: runs the chain on the target; with Lightning on the form, the whole chain also runs on neighbours.</summary>
		void Hit(SpellHit hit) {
			Run(0, hit);
			int chain = Spell.FormStats.Chain;
			if (chain > 0 && !IsBranch && !RapidOnly && !DigOnly)
				Jump(hit, chain, (branch, npc) => branch.Run(0, SpellHit.At(npc)));
		}

		/// <summary>
		/// Runs effects from index <paramref name="from"/> on the target. A flow effect (Delay, Echo) decides what happens to the rest:
		/// Delay queues it, Echo runs it now and once more later.
		/// </summary>
		public void RunFrom(int from, SpellHit hit) => Run(from, hit);

		void Run(int from, SpellHit hit) {
			var effects = Spell.Effects;
			for (int i = from; i < effects.Count; i++) {
				var e = effects[i];
				if (Spell.Form.Ignores(e.Glyph) || SkipSlowEffects && e.Glyph is Glyphs.Families.ControlEffect or Glyphs.Families.HealingEffect)
					continue;
				if (SkipTerrain && e.Glyph is EffectGlyph { ShapesTerrain: true })
					continue;
				if (DigOnly) {
					if (e.Glyph is FlowEffect)
						return;
					if (e.Glyph is not EffectGlyph { ShapesTerrain: true })
						continue;
				}
				else if (RapidOnly && e.Glyph is EffectGlyph { Rapid: false }) {
					if (e.Glyph is FlowEffect)
						return;
					// a damage effect without its heavy part (explosion, star): a plain creature hit, otherwise rapid hits
					// would not hit at all with an Explosion in the chain
					if (e.Glyph is Glyphs.Families.StrikeEffect { PlainOnRapid: true } strike && hit.Kind == SpellHitKind.Creature && hit.Npc.active)
						strike.PlainHit(this, hit.Npc, e.Stats);
					continue;
				}
				if (e.Glyph is FlowEffect flow) {
					if (!flow.Flow(this, hit, i + 1, e.Stats))
						return;
					continue;
				}
				if (!hit.Apply(this, e))
					return;   // target gone (the creature died)
				if (e.Stats.Chain > 0 && !IsBranch && !RapidOnly) {
					var effect = e;
					Jump(hit, e.Stats.Chain, (branch, npc) => SpellHit.At(npc).Apply(branch, effect));
				}
			}
		}

		/// <summary>
		/// Lightning: a discharge from the hit to the nearest creatures (not the target) within <see cref="ChainRangeTiles"/>;
		/// on each, <paramref name="run"/> fires in a branch with damage x<see cref="ChainDamage"/>. One sound per hit, arcs: <see cref="LightningArc"/>.
		/// </summary>
		void Jump(SpellHit from, int chain, Action<SpellCast, NPC> run) {
			var origin = from.World;
			int skip = from.Kind == SpellHitKind.Creature ? from.Npc.whoAmI : -1;
			float range = ChainRangeTiles * 16f;
			var near = new System.Collections.Generic.List<NPC>();
			foreach (var n in Main.ActiveNPCs)
				if (n.whoAmI != skip && CanTarget(n) && Vector2.Distance(n.Center, origin) <= range)
					near.Add(n);
			var targets = near.OrderBy(n => Vector2.DistanceSquared(n.Center, origin))
				.Take(JumpsPerChain * chain)
				.ToList();
			if (targets.Count == 0)
				return;
			var branch = Fork();
			branch.IsBranch = true;
			branch.DamageScale *= ChainDamage;
			branch.DigChance *= ChainDamage;   // a weaker copy digs like an area, not at once
			foreach (var npc in targets) {
				LightningArc.Spawn(Source, Caster.whoAmI, origin, npc.Center);
				if (Reactions.IsWet(npc)) {
					// "Conductor" reaction: a wet target takes double lightning
					var wet = branch.Fork();
					wet.IsBranch = true;
					wet.DamageScale *= Reactions.ConductBonus;
					Reactions.Show(npc, "Conduct", new Color(140, 190, 255), SoundID.Item93);
					run(wet, npc);
					continue;
				}
				run(branch, npc);
			}
			SoundEngine.PlaySound(SoundID.Item94 with { Volume = 0.5f, MaxInstances = 2 }, origin);
		}

		/// <summary>
		/// Deals spell damage: knockback away from the caster (or along <paramref name="direction"/>), crit by magic crit chance.
		/// <paramref name="armorPenetration"/> is the defense ignored (Crush). Vampirism heals from here. Returns damage before defense.
		/// </summary>
		public int Strike(NPC npc, int damage, float knockback, int direction = 0, int armorPenetration = 0, GlyphStats effectStats = default) {
			// Armor Break augments stack on that with diminishing weight: the biggest source in full, each next at half (Crush 20 + Armor Break III = 30)
			// the effect's and the form's own penetration add up as always (Flamethrower + Crush = 35)
			var sources = new System.Collections.Generic.List<int> { armorPenetration + ArmorPenetration };
			sources.AddRange(Spell.FormStats.ArmorBreakValues);
			sources.AddRange(effectStats.ArmorBreakValues);
			armorPenetration = GlyphStats.CombineArmor(sources);
			if (armorPenetration > 0)
				damage += Math.Min(armorPenetration, npc.defense) / 2;   // defense cuts damage by half its value
			if (direction == 0)
				direction = npc.Center.X >= Caster.Center.X ? 1 : -1;
			using (Net.FxMirror.Pause())   // vanilla syncs the hit itself (number, sound, blood)
				Caster.ApplyDamageToNPC(npc, damage, knockback, direction, RollCrit(GlyphStats.CritPerPrecision * (Spell.FormStats.Precision + effectStats.Precision)), DamageClass.Magic, true);
			DrainedNPC.OnSpellDamage(Caster, npc, damage);
			SiphonNPC.OnSpellDamage(Caster, npc, damage);
			return damage;
		}

		/// <summary>
		/// Effect damage: tier 1 base x book power x Amplify x effect Radius price x repeat (50%, 25%) x form price
		/// (Split, Radius), then the player's magic bonuses.
		/// </summary>
		public int MagicDamage(float baseDamage, GlyphStats stats = default) =>
			(int)MathF.Round(Caster.GetTotalDamage(DamageClass.Magic).ApplyTo(baseDamage * Book.Power * stats.PowerMultiplier * stats.SpreadPenalty * stats.RepeatScale * DamageScale), MidpointRounding.AwayFromZero);

		public bool RollCrit(float bonus = 0f) => Main.rand.NextFloat(100f) < Caster.GetTotalCritChance(DamageClass.Magic) + Book.Crit + bonus;   // + book prefix, Precision

		/// <summary>
		/// "Around me": Self with Radius. Harmful effects then hit creatures around and spare the caster;
		/// beneficial ones reach the caster and nearby allies.
		/// </summary>
		public bool AroundMe => Spell.Form.CentersOnCaster && Spell.FormStats.Radius > 0;

		/// <summary>Whether this player can be harmed: yourself always, another only with PvP on both and not on one team.</summary>
		public bool CanHarm(Player target) =>
			target.whoAmI == Caster.whoAmI
			|| (Caster.hostile && target.hostile && (Caster.team == 0 || Caster.team != target.team));

		/// <summary>
		/// Whether a bolt stops on this player: it has something to give (a buff), or something to harm with and PvP is on.
		/// Without this a damaging bolt would get stuck in a friend and waste the hit.
		/// </summary>
		public bool Reaches(Player target) =>
			target.whoAmI != Caster.whoAmI && (Spell.HelpsAllies || (Spell.HarmsAllies && CanHarm(target)));

		/// <summary>
		/// Spell damage on a player. On yourself: no invulnerability frames (otherwise Self then Harm for 2 mana would be
		/// immortality on a button) and no dodges; it can kill. On another: like a vanilla PvP projectile.
		/// </summary>
		public void HurtPlayer(Player target, int damage, float knockback = 0f) {
			if (damage <= 0 || target.dead || !CanHarm(target))
				return;
			using var synced = Net.FxMirror.Pause();   // the hurt packet plays the sound and blood for everyone
			int dir = target.Center.X >= Caster.Center.X ? 1 : -1;
			if (target.whoAmI == Caster.whoAmI) {
				if (target.whoAmI != Main.myPlayer)
					return;
				var reason = PlayerDeathReason.ByCustomReason(Terraria.Localization.NetworkText.FromKey("Mods.ArcaneSyntax.SelfHarm.Death", target.name));
				bool immune = target.immune;
				int immuneTime = target.immuneTime;
				target.immune = false;
				target.immuneTime = 0;
				target.Hurt(reason, damage, dir, pvp: false, quiet: false, cooldownCounter: -1, dodgeable: false, knockback: knockback);
				target.immune = immune;
				target.immuneTime = immuneTime;
				return;
			}
			var pvp = PlayerDeathReason.ByPlayerItem(Caster.whoAmI, Caster.HeldItem);
			target.Hurt(pvp, damage, dir, out var info, pvp: true, quiet: false, knockback: knockback);
			if (Main.netMode != NetmodeID.SinglePlayer)
				NetMessage.SendPlayerHurt(target.whoAmI, info);
		}

		/// <summary>
		/// Fizzle: the effect has nothing to do with this target (Harm on a tile). Sparks in the spell colour and a quiet click,
		/// once per glyph per cast so that Stream does not crackle.
		/// </summary>
		public void Fizzle(EffectGlyph effect, Vector2 at) {
			if (!FirstTime(("fizzle", effect)))
				return;
			for (int i = 0; i < 8; i++) {
				Core.Visuals.InkSparks.Spawn(at, Main.rand.NextVector2Circular(1.6f, 1.6f), effect.InkColor * 0.53f, 0.8f, Core.Visuals.InkSparks.Motion.Float);
			}
			SoundEngine.PlaySound(SoundID.MenuTick with { Pitch = -0.4f, Volume = 0.6f, MaxInstances = 2 }, at);
		}

		/// <summary>
		/// Distance from a point to a creature's body (to the nearest hitbox point; 0 inside). For area hits: measured
		/// from the centre, a big boss whose body is in the zone but whose centre is not would take no damage.
		/// </summary>
		public static float Reach(NPC npc, Vector2 at) => Vector2.Distance(Vector2.Clamp(at, npc.TopLeft, npc.BottomRight), at);

		/// <summary>Whether this creature can be hit (enemies and dummies, not town NPCs).</summary>
		public static bool CanTarget(NPC npc) =>
			npc.active && (npc.type == NPCID.TargetDummy || (!npc.friendly && !npc.dontTakeDamage && npc.lifeMax > 5));
	}
}
