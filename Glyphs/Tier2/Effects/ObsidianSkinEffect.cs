using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>Obsidian Skin: vanilla potion buff, immunity to lava (see <see cref="PotionBuffEffect"/>).</summary>
	public class ObsidianSkinEffect : PotionBuffEffect
	{
		public override int Tier => 2;
		protected override int Buff => BuffID.ObsidianSkin;
		protected override int Potion => ItemID.ObsidianSkinPotion;
		public override Color InkColor => new(120, 70, 150);
		public override InkStyle InkStyle => InkStyle.Fire;
	}
}
