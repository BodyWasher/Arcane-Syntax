// Gravity lenses over the whole picture (Lenses.cs): up to 4, each pulls the picture toward its centre - strongest just
// outside the radius, fading smoothly to nothing at 2.4 radii - with a faint colour split. Round in world px on any aspect.
// lenses[i] = (world x, world y, radius, strength); strength 0 = unused. Like HitFrame.fx: uScreenPosition and the
// positions both carry the off-screen range, so it cancels in the difference.

sampler uImage0 : register(s0);
float uOpacity;
float2 uScreenPosition;
float2 uScreenResolution;
float4 lenses[4];

float4 Lens(float2 coords : TEXCOORD0) : COLOR0
{
	float on = step(0.0001, uOpacity);
	float2 world = coords * uScreenResolution + uScreenPosition;
	float2 offset = float2(0.0, 0.0);
	for (int i = 0; i < 4; i++)
	{
		float2 d = world - lenses[i].xy;
		float dist = length(d);
		float r = max(lenses[i].z, 1.0);
		float2 dir = d / max(dist, 0.0001);
		// bends light toward the centre: zero at the centre, peaks near the rim, gone at 2.4 r
		float f = smoothstep(0.0, r, dist) * (1.0 - smoothstep(r, r * 2.4, dist));
		offset += dir * f * lenses[i].w * r * 0.22 / uScreenResolution;
	}
	offset *= on;

	float3 col;
	col.r = tex2D(uImage0, coords + offset * 1.02).r;
	col.g = tex2D(uImage0, coords + offset).g;
	col.b = tex2D(uImage0, coords + offset * 0.98).b;
	return float4(col, 1.0);
}

technique Technique1
{
	pass Lens { PixelShader = compile ps_3_0 Lens(); }
}
