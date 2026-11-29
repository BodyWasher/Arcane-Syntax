// Orbital Strike: a column of light from the sky, on a quad drawn by SpriteBatch (uv.x along it - 0 at the top, 1 at the ground;
// uv.y across), light added to the picture. The quad is wider than the beam: the glow spreads out past the body and fades.
// How it is built:
//   glow     a sharp gaussian line + a wider hot band + an exponential tail (d = distance from the axis): an extremely narrow
//            white-hot centre and a long smooth falloff - "white core, colour spreading smoothly" instead of bands
//   palette  five steps built from the spell colour (white, pale, ink, deep, dusk); which step a pixel takes is its distance
//            from the axis pushed around by scrolling noise, so strands of light and dark colour pour down the beam
//   edges    the colour is pushed deeper towards the edges (saturated rim, not a washed-out one)
//   streaks  a second texture of long thin strands scrolls down faster and is added on top (the "electric" grain)
//   ends     the top fades over fadeTop, the bottom over fadeBottom with a ragged noisy edge
//   side     light spilling out of both edges to the quad's edge (`inner` = the beam's share of the quad)
//   cover    the body partly hides the background (alpha > 0, premultiplied) - a dense centre, not a see-through one
//   burst    (0..1) the first ticks: wider, whiter;  alpha fades all;  dense 0 = the thin warning beam (core only)

float time;
float alpha;
float burst;
float lengthRepeat;   // the length in units of the width
float fadeTop;
float fadeBottom;
float seed;
float widthPx;
float dense;          // 1 the strike, 0 the thin warning beam
float3 ink;           // the spell's colour
float inner;          // the beam's share of the quad (the rest is the side light); 1 = no side light
float alongStart;     // the top's world height in widths: the pattern stays put in the world

texture noiseTex;
sampler2D noiseSampler : register(s1) = sampler_state { texture = <noiseTex>; AddressU = wrap; AddressV = wrap; MinFilter = linear; MagFilter = linear; };
texture pourTex;
sampler2D pourSampler : register(s2) = sampler_state { texture = <pourTex>; AddressU = wrap; AddressV = wrap; MinFilter = linear; MagFilter = linear; };

float N(float2 p) { return tex2D(noiseSampler, p).r; }
float Pour(float2 p) { return tex2D(pourSampler, p).r; }

// five steps from the hot centre to the dusky rim, all from the spell colour
float3 InkRamp(float t)
{
	float3 c0 = float3(1.0, 0.99, 0.97);
	float3 c1 = lerp(ink, float3(1.0, 1.0, 1.0), 0.3);
	float3 c2 = ink;
	float3 c3 = ink * 0.62 + float3(0.04, 0.0, 0.06);
	float3 c4 = ink * 0.28 + float3(0.05, 0.02, 0.08);
	t = saturate(t) * 4.0;
	float3 a = lerp(c0, c1, saturate(t));
	a = lerp(a, c2, saturate(t - 1.0));
	a = lerp(a, c3, saturate(t - 2.0));
	return lerp(a, c4, saturate(t - 3.0));
}

float4 PS(float4 vc : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
	// every profile across is a smooth curve (gaussians, powers) that reaches ~0 on its own: no cut-offs, so no visible
	// band edges between the core, the body and the side light
	float q = abs(uv.y - 0.5) * 2.0;          // 0 .. 1 across the whole quad
	float s = (uv.y - 0.5) * 2.0 / inner;     // across the beam's part: |s| = 1 at the beam's nominal edge
	float d = abs(s);
	float along = alongStart + uv.x * lengthRepeat;   // in widths, anchored to the world (the top may move, the pattern does not)

	// scrolling noise: slow broad flow + the strands
	float n = N(float2(along * 0.35 - time * 1.1 + seed, s * 0.45 + 0.3));
	float n2 = N(float2(along * 0.9 - time * 2.3 + seed * 1.7, s * 1.1 + 0.7));
	float flow = n * 0.6 + n2 * 0.4;

	// the white line and the hot band round it
	float cw = 0.018 + 0.016 * burst;   // larger values burn a wide white band in game
	float core = exp(-pow(d / cw, 2.0)) + exp(-pow(d / (cw * 3.0), 2.0)) * 0.25;
	// the body: a broad gaussian of strong colour, breathing with the flow
	float bodyP = exp(-pow(d / 0.6, 2.0));
	float body = bodyP * 0.85 * (0.75 + 0.5 * flow);
	// strands pouring down inside the body
	float fall1 = Pour(float2(along * 0.6 - time * 3.4 + seed, uv.y * 1.3));
	float fall2 = Pour(float2(along * 1.4 - time * 5.2 + seed * 2.1, uv.y * 2.1 + 0.37));
	float pour = saturate(fall1 * 0.65 + fall2 * 0.5 - 0.35) * bodyP;
	// side light: out of both edges to the quad's edge, a power curve over the whole quad
	float side = pow(1.0 - q, 2.4) * 0.3 * (0.85 + 0.3 * flow) * (1.0 + 0.8 * burst);

	// colour by distance, pushed by the noise; the core white
	float tone = d * 2.0 + (flow - 0.5) * 0.35 * dense - burst * 0.2;
	float3 col = InkRamp(tone);
	col = lerp(col, float3(1.0, 0.99, 0.97), saturate(core - 0.6));

	float beamLight = core * (0.9 + 0.2 * flow) + (body + pour * 0.3) * dense;
	// the warning beam: the line and a short soft tail only
	beamLight = lerp(core + exp(-d / 0.12) * 0.25, beamLight, dense);
	float sideLight = side * dense;

	// ends: soft top, ragged landing that fades a little below the ground
	float rag = (n2 - 0.5) * 0.004;
	float ends = smoothstep(0.0, fadeTop, uv.x) * smoothstep(0.0, fadeBottom, 1.0 - uv.x + rag) * alpha;

	float3 light = col * saturate(beamLight) + ink * sideLight;
	// cover: the body hides what is behind it (premultiplied), strongest in the middle, fading smoothly with the side light
	float cover = saturate(bodyP * 0.85 + pow(1.0 - q, 2.0) * 0.2) * dense;
	return float4(light * ends, cover * ends) * vc.a;
}

technique Technique1
{
	pass Beam
	{
		PixelShader = compile ps_3_0 PS();
	}
}
