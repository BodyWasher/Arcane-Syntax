using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Forms.Slash
{
	/// <summary>
	/// Slash (tier-5 form): a free magic blade plays an attack clip (<see cref="SlashClip"/>) toward the cursor. Every
	/// creature the blade touches in the hit window gets the whole chain at <see cref="HitDamage"/>, once per swing
	/// (mirror blades of one cast included). Clip attacks cycle; the blade takes the spell colour.
	/// </summary>
	public class SlashForm : FormGlyph
	{
		public override int Tier => 5;
		public override int ManaCost => 6;   // 5 per cast with Harm after the tier-5 book discount
		public override int CastWeight => 2;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Tile | SpellTarget.Point;

		/// <summary>Radius enlarges the blade, Split adds mirror blades, Phase cuts through walls, Shatter sends shards from each hit. Pierce, Bounce and Accelerate are meaningless: the blade already hits everything on its arc.</summary>
		public override AugmentStat AcceptedAugments => AugmentStat.Radius | AugmentStat.Split | AugmentStat.Phase | AugmentStat.Shatter;
		public override int UseTime => SlashClip.Cadence;   // attack length minus the overlap: 20 - 6 = 14

		public override int PlaceholderIcon => ItemID.TerraBlade;
		public override Color InkColor => SlashSwing.DefaultInk;
		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.TerraBlade);

		/// <summary>Chain damage multiplier per creature hit.</summary>
		public const float HitDamage = 2.4f;

		public override void Cast(SpellCast cast) {
			var player = cast.Caster;
			var stats = cast.Spell.FormStats;
			cast.DamageScale *= HitDamage * stats.SpreadPenalty;
			cast.DigChance *= stats.SpreadPenalty * Common.TerrainSweep.Chance;
			var toAim = cast.Aim - player.MountedCenter;
			int dir = toAim.X >= 0f ? 1 : -1;
			// cycle by attack count: the index is packed into two digits (PackDir), and an unbounded counter would spill into the Radius digits after ~100 swings
			var slashPlayer = player.GetModPlayer<SlashPlayer>();
			int attack = slashPlayer.NextAttack % SlashClip.All.Count;
			slashPlayer.NextAttack = attack + 1;
			int parts = GlyphStats.SplitParts(stats.Split);
			for (int part = 0; part < parts; part++) {
				int id = Projectile.NewProjectile(cast.Source, player.MountedCenter, Vector2.Zero, ModContent.ProjectileType<SlashSwing>(), 0, 0f, player.whoAmI,
					SlashSwing.Pack(cast.Spell.Ink), SlashSwing.PackAim(toAim.ToRotation(), cast.Spell.Style),
					SlashSwing.PackDir(dir, attack, stats.Radius, stats.Phase > 0, part));
				if (Main.projectile[id].ModProjectile is SlashSwing swing)
					swing.Begin(cast);
			}
			SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.1f, PitchVariance = 0.15f, Volume = 0.8f }, player.Center);
		}
	}

	/// <summary>Index of the next clip attack (cycled).</summary>
	public class SlashPlayer : ModPlayer
	{
		public int NextAttack;
	}
}
