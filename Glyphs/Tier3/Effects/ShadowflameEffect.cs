using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Glyphs.Families;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Status;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier3.Effects
{
	/// <summary>Applies Shadowflame for 4 s (+2 s per Extend).</summary>
	public class ShadowflameEffect : AfflictionEffect
	{
		public override int Tier => 3;
		public override int ManaCost => 1;
		public override GlyphSource Source => GlyphSource.Found;
		public override GlyphLoot Loot => new() { Npcs = new int[] { NPCID.GoblinSummoner }, NpcDropDenominator = 3 };
		public override int PlaceholderIcon => ItemID.ShadowFlameHexDoll;
		public override Color InkColor => new(150, 60, 230);
		public override InkStyle InkStyle => InkStyle.Shadow;

		protected override int Buff => BuffID.ShadowFlame;
		protected override int BaseSeconds => 4;
		protected override int SecondsPerExtend => 2;
	}
}
