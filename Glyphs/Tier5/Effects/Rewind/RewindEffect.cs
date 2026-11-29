using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Rewind
{
	/// <summary>Rewind (self only): carries the player back along their own recorded path to where they were 3 s ago, with that HP; not a teleport.
	/// Invulnerable while carried; afterwards a 30 s debuff blocks another Rewind. One per spell, weight 3. Visuals: <see cref="RewindPlayer"/>.</summary>
	public class RewindEffect : EffectGlyph
	{
		public override int Tier => 5;
		public override int ManaCost => 25;
		public override int CastWeight => 3;
		public override string OncePerSpell => "Rewind";
		public override SpellTarget Targets => SpellTarget.Self;
		public override int PlaceholderIcon => ItemID.MagicMirror;
		public override Color InkColor => new(225, 200, 255);
		public override InkStyle InkStyle => InkStyle.Arcane;

		public override void Essence(Recipe recipe) {
			recipe.AddIngredient(ItemID.MagicMirror);
			recipe.AddIngredient(ItemID.LunarBar, 5);
		}

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI != cast.Caster.whoAmI || target.whoAmI != Main.myPlayer || !cast.FirstTime(this))
				return;
			if (target.HasBuff(ModContent.BuffType<RewindSpent>()) || !target.GetModPlayer<RewindPlayer>().Start())
				cast.Fizzle(this, target.Center);
		}
	}

	/// <summary>Rewind spent: no new Rewind for 30 s.</summary>
	public class RewindSpent : ModBuff
	{
		public const int Ticks = 30 * 60;

		public override string Texture => $"Terraria/Images/Buff_{BuffID.Slow}";

		public override void SetStaticDefaults() {
			Main.debuff[Type] = true;
			BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
		}
	}
}
