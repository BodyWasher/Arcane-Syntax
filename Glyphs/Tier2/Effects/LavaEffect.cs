using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Glyphs.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneSyntax.Glyphs.Tier2.Effects
{
	/// <summary>
	/// Lava: places lava like a bucket (see <see cref="LiquidEffect"/>). Makes obsidian with Water; Evaporate removes it. Radius makes a square. Craft: lava bucket.
	/// </summary>
	public class LavaEffect : LiquidEffect
	{
		public override int ManaCost => 2;
		public override int PlaceholderIcon => ItemID.LavaBucket;
		public override Color InkColor => new(255, 110, 40);
		public override InkStyle InkStyle => InkStyle.Fire;
		protected override int Liquid => LiquidID.Lava;
		public override bool Harmful => true;   // lava under another player only with PvP
		protected override SoundStyle Sound => SoundID.SplashWeak with { Pitch = -0.4f };

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.LavaBucket);
	}
}
