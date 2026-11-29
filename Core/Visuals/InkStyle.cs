namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// Colouring material of a spell: not only the colour but what the light is made of. The colour is
	/// <see cref="Glyphs.Glyph.InkColor"/>; the pattern and how the trail dissolves come from the material. A spell takes its
	/// material from its first effect (<see cref="Spells.CompiledSpell.Style"/>). Each material has its own trail shader
	/// <c>Assets/FX/Shaders/Trail_&lt;Material&gt;.fx</c> (<see cref="InkMaterials"/>). Keep the numbers: the material travels
	/// over the network in the projectile's ai.
	/// </summary>
	public enum InkStyle
	{
		/// <summary>Pure magic: even light with flowing veins (Harm, Delay and everything without its own material).</summary>
		Arcane = 0,
		/// <summary>Fire: flame tongues, a white-hot core; the trail burns out into smoke with a glowing rim.</summary>
		Fire = 1,
		/// <summary>Frost: faceted shards, a white frosty rim, rime glints; crumbles along cracks.</summary>
		Frost = 2,
		/// <summary>Water: waves along the trail, highlights, a foamy rim; spreads out.</summary>
		Water = 3,
		/// <summary>Nature and poison: cell veins, thick glowing sap; drips off.</summary>
		Nature = 4,
		/// <summary>Blood: a dark thick body, a scarlet rim, slow streaks.</summary>
		Blood = 5,
		/// <summary>Shadow: a dark middle with patches, a bright rim; parts like smoke.</summary>
		Shadow = 6,
		/// <summary>Light and holiness: soft radiance, a gold-white core, star glints; melts into sparkles.</summary>
		Holy = 7,
		/// <summary>Wind: many thin pale strands along the trail; tears into wisps.</summary>
		Wind = 8,
		/// <summary>Earth: grainy, stepped, dusty; crumbles into bits.</summary>
		Earth = 9,
	}
}
