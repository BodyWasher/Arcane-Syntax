using System.ComponentModel;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>Visuals preset.</summary>
	public enum VisualPreset
	{
		/// <summary>Full effects: particles without a cap, ink pixels, vanilla dust limit at the maximum.</summary>
		ArcaneSyntax,
		/// <summary>Weak: ink sparks and pixels are capped, the vanilla dust limit is left alone.</summary>
		Weak,
		/// <summary>Weakest: a lower cap, no ink pixels at all.</summary>
		Weakest,
	}

	/// <summary>Client settings: the visuals preset and the book font.</summary>
	public class VisualsConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ClientSide;

		[DefaultValue(VisualPreset.ArcaneSyntax)]
		[DrawTicks]
		public VisualPreset Preset;

		/// <summary>Draw book and handbook text in Terraria's regular font instead of the pixel font.</summary>
		[DefaultValue(false)]
		public bool VanillaBookFont;

		static VisualsConfig Instance => ModContent.GetInstance<VisualsConfig>();

		public static VisualPreset Current => Instance?.Preset ?? VisualPreset.ArcaneSyntax;

		public static bool UseVanillaFont => Instance?.VanillaBookFont ?? false;

		/// <summary>Ink spark cap: 0 means none.</summary>
		public static int SparkCap => Current switch { VisualPreset.Weak => 1500, VisualPreset.Weakest => 600, _ => 0 };

		/// <summary>Ink pixel cap: 0 means none, -1 means no pixels.</summary>
		public static int PixelCap => Current switch { VisualPreset.Weak => 1500, VisualPreset.Weakest => -1, _ => 0 };
	}
}
