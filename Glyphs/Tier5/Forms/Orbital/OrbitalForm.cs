using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Forms.Orbital
{
	/// <summary>
	/// Orbital Strike (tier-5 held form): while the button is held, a wide column of light burns down from the sky and
	/// follows the cursor; released, it narrows and fades. The first cast places the column (a thin aiming beam); every
	/// later cast is a pulse that runs the whole chain on each creature in it at <see cref="PulseDamage"/>. Cast, pulse
	/// and mana share one rhythm and chain weight does not slow it. Light effects fire every pulse, the rest every
	/// <see cref="FullEvery"/>th. Radius widens the column, Split adds columns.
	/// </summary>
	public class OrbitalForm : FormGlyph
	{
		public override int Tier => 5;
		public override int ManaCost => 10;
		public override int CastWeight => 2;
		public override int UseTime => 5;
		public override bool IgnoresWeight => true;
		public override SpellTarget Produces => SpellTarget.Creature | SpellTarget.Ally | SpellTarget.Tile | SpellTarget.Point;
		public override AugmentStat AcceptedAugments => AugmentStat.Split | AugmentStat.Radius | AugmentStat.Speed | AugmentStat.Homing;
		public override int PlaceholderIcon => ItemID.LunarFlareBook;
		public override Color InkColor => new(170, 215, 255);

		/// <summary>A scroll cannot hold the button, so it fires a one-second burst.</summary>
		public override int ScrollBurst => 60;

		/// <summary>Chain damage multiplier of each pulse, per creature in the column.</summary>
		public const float PulseDamage = 1.6f;

		/// <summary>Defense ignored by each pulse.</summary>
		public const int ArmorBurn = 25;

		/// <summary>Every Nth pulse is full (whole chain, tiles, wave sound); the others run only light effects.</summary>
		public const int FullEvery = 2;

		/// <summary>Column width in px, and the fractional widening per Radius.</summary>
		public const float Width = 256f, WidthPerRadius = 0.5f;

		/// <summary>The first cast and casts while the column is still aiming are free; mana is paid per pulse.</summary>
		public override bool CastIsFree(Player caster) {
			var beam = OrbitalStrike.Find(caster, 0);
			return beam == null || beam.Warming;
		}

		/// <summary>Only damage, afflictions, marks, control, healing, light, flow and digging work; other utilities would spam every pulse.</summary>
		public override bool Ignores(EffectGlyph effect) => !(effect is Core.Glyphs.Families.StrikeEffect or Core.Glyphs.Families.AfflictionEffect
			or Core.Glyphs.Families.MarkEffect or Core.Glyphs.Families.ControlEffect or Core.Glyphs.Families.HealingEffect
			or FlowEffect or Tier1.Effects.Light.LightEffect or Common.PickaxeEffect);

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.LunarFlareBook);

		public override void Cast(SpellCast cast) {
			var stats = cast.Spell.FormStats;
			cast.InFlight = true;
			cast.DamageScale *= PulseDamage * stats.SpreadPenalty;
			cast.DigChance *= stats.SpreadPenalty;
			cast.ArmorPenetration += ArmorBurn;
			float width = Width * (1f + WidthPerRadius * stats.Radius);
			int parts = GlyphStats.SplitParts(stats.Split);
			for (int i = 0; i < parts; i++) {
				float off = (i - (parts - 1) / 2f) * width * 1.1f;
				var beam = OrbitalStrike.Find(cast.Caster, i);
				if (beam != null)
					beam.Pulse(cast, width);
				else
					OrbitalStrike.Spawn(cast, cast.Aim, width, off, i);
			}
		}
	}
}
