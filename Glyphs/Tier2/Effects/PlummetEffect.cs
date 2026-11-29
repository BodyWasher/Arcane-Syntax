using ArcaneSyntax.Core.Net;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Status;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>
	/// Plummet: Launch reversed, hurls down. A creature is thrown with force and takes weak damage (3 x book power) when it lands (<see cref="PlummetedNPC"/>);
	/// bosses and creatures without knockback do not move and take it at once. Self: a sharp dive. A repeat adds a push (75%, 50%) like Launch. Craft: gravitation potion.
	/// </summary>
	public class PlummetEffect : ControlEffect
	{
		public override int Tier => 2;
		public override int ManaCost => 1;
		public override int PlaceholderIcon => ItemID.GravitationPotion;
		public override Color InkColor => new(150, 120, 200);
		public override InkStyle InkStyle => InkStyle.Shadow;
		public override AugmentStat AcceptedAugments => AugmentStat.Power | AugmentStat.Radius;

		/// <summary>Force effect: a repeat adds a downward push (75%, 50%).</summary>
		public override int MaxRepeats => GlyphStats.MaxRepeats;

		public const int BaseDamage = 3;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.GravitationPotion);

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			float down = 22f + 4f * stats.Power;   // sharp dive
			target.velocity.Y = stats.Repeat > 0 ? target.velocity.Y + down * stats.GentleRepeatScale : down;
			Sparks(target.Top, target.width);
		}

		protected override void ControlCreature(SpellCast cast, NPC npc, GlyphStats stats) {
			int damage = cast.MagicDamage(BaseDamage, stats);
			if (!Common.Slam.Movable(npc) || !npc.active) {
				cast.Strike(npc, damage, 0f);   // bosses, worms, unmovable: not thrown, damage at once
				return;
			}
			PlummetedNPC.Arm(npc, cast, damage, InkColor);
			Sparks(npc.Top, npc.width);
		}

		void Sparks(Vector2 top, int width) {
			for (int i = 0; i < 10; i++) {
				Core.Visuals.InkSparks.Spawn(top + new Vector2(Main.rand.NextFloat(-width / 2f, width / 2f), 0f), new Vector2(0f, Main.rand.NextFloat(2f, 5f)), InkColor, 1.1f, Core.Visuals.InkSparks.Motion.Float);
			}
		}
	}

	/// <summary>
	/// A creature thrown by Plummet: moved by us (<see cref="Common.Slam"/>) so flyers fall too and hit the nearest surface; a point-blank platform is skipped.
	/// Damage lands on impact, or after <see cref="MaxTicks"/> if it never lands (abyss); impact spawns pixels and sparks from the feet. Synced to every client (SpellNet).
	/// </summary>
	public class PlummetedNPC : GlobalNPC
	{
		const int MaxTicks = 60;
		/// <summary>Fall speed in px/tick: linear and fast.</summary>
		const float Speed = 32f;

		SpellCast cast;
		int damage, left, skipRow = -1;
		Color ink;

		public override bool InstancePerEntity => true;

		/// <summary>Throw down (a repeat in the same chain accumulates damage into one impact).</summary>
		public override void Load() => SpellNet.Register(nameof(PlummetedNPC), r => {
			var npc = r.ReadNpc();
			var ink = r.ReadColor();
			if (npc != null)
				Arm(npc, null, 0, ink);
		});

		public static void Arm(NPC npc, SpellCast cast, int damage, Color ink) {
			SpellNet.Send(nameof(PlummetedNPC), w => {
				w.WriteNpc(npc);
				w.WriteColor(ink);
			});
			using var synced = FxMirror.Pause();   // every client runs Arm itself
			var p = npc.GetGlobalNPC<PlummetedNPC>();
			if (p.left > 0 && p.cast == cast)
				p.damage += damage;
			else {
				p.cast = cast;
				p.damage = damage;
				p.skipRow = Common.Slam.PlatformUnder(npc);
				Core.Visuals.Booms.Ring(npc.Top, Vector2.UnitY, npc.width * 0.7f + 16f, ink, 12);   // one ring at the start
			}
			p.ink = ink;
			p.left = MaxTicks;
		}

		public override void PostAI(NPC npc) {
			if (left <= 0)
				return;
			left--;
			bool landed = Common.Slam.Step(npc, Speed, skipRow);
			if (!landed && left > 0) {
				Core.Visuals.Booms.Trail(npc, ink);   // Levitation fall trail, only while falling
				return;
			}
			left = 0;
			if (Main.netMode == NetmodeID.Server)
				npc.netUpdate = true;
			if (cast != null && SpellCast.CanTarget(npc))
				cast.Strike(npc, damage, 0f);
			if (!Main.dedServ && landed) {
				var feet = npc.Bottom;
				SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.5f, Volume = 0.5f }, feet);
				Core.Visuals.Booms.Impact(feet, npc.width * 0.8f + 24f, ink);   // flash, pillar, ground waves, like Levitation
				if (Vector2.Distance(Main.LocalPlayer.Center, npc.Center) < 1000f)
					Core.Visuals.ScreenFx.Shake(1.5f);
				InkPixels.Burst(feet, 60 + npc.width, 8f, InkStyle.Shadow, ink, -Vector2.UnitY, 2.8f, 36);
				InkPixels.Burst(feet, 20, 10f, InkStyle.Shadow, ink, -Vector2.UnitY, 1.6f, 30, InkPixels.Kind.Spark);
				for (int i = 0; i < 24; i++)
					InkSparks.Spawn(feet + new Vector2(Main.rand.NextFloat(-npc.width / 2f, npc.width / 2f), -2f), new Vector2(Main.rand.NextFloat(-5f, 5f), -Main.rand.NextFloat(0.5f, 3f)),
						ink, 1.2f, InkSparks.Motion.Burst);
			}
			cast = null;
		}
	}
}
