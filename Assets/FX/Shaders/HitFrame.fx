// Refraction rings (Shockwaves.cs) over the whole picture: up to 8 rings, each expanding or contracting, round in world px on
// any aspect. A ring acts as a lens (pushes the picture out inside the band, in outside it), splits colour on the band only and
// warms it faintly. rings[i] = (world x, world y, current radius, band width); ringPower[i] = current strength, 0 = unused.

sampler uImage0 : register(s0);
float uOpacity;
float2 uScreenPosition;
float2 uScreenResolution;
float4 rings[8];
float ringPower[8];

float4 Hit(float2 coords : TEXCOORD0) : COLOR0
{
	// no branches: the old compiler mangles them (when off, every term below is zero and the picture is unchanged)
	float on = step(0.0001, uOpacity);
	float2 world = coords * uScreenResolution + uScreenPosition;
	float2 offset = float2(0.0, 0.0);
	float wsum = 0.0;
	for (int i = 0; i < 8; i++)
	{
		float2 d = world - rings[i].xy;
		float dist = length(d);
		float r = rings[i].z;
		float w = saturate(1.0 - abs(dist - r) / max(rings[i].w, 0.0001));
		w = w * w * (3.0 - 2.0 * w);
		float p = ringPower[i];
		float2 dir = d / max(dist, 0.0001);
		offset += dir * (-sign(dist - r)) * w * p * 14.0 / uScreenResolution;
		wsum += w * p;
	}
	offset *= on;

	float3 col;
	col.r = tex2D(uImage0, coords + offset * 1.25).r;
	col.g = tex2D(uImage0, coords + offset).g;
	col.b = tex2D(uImage0, coords + offset * 0.75).b;
	col += float3(1.0, 0.6, 0.25) * saturate(wsum) * 0.06 * on;
	return float4(col, 1.0);
}

technique Technique1
{
	pass Hit { PixelShader = compile ps_3_0 Hit(); }
}
