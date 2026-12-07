// An expanding ring band (the Ring form), drawn on a world quad. Ported from Starborn's Purifying Wave: a crisp bright
// front edge, a body in the spell colour lit by noise, the trailing edge frayed into holes. Pixelated to the 2x2 art grid.

sampler uImage0 : register(s0);

float quadSize;      // world px across the quad
float radius;        // outer edge, world px
float width;         // band width, world px
float alpha;
float time;
float3 ink;          // spell colour
float3 rim;          // front edge colour
float seed;

texture noiseTex;
sampler2D noiseSampler = sampler_state { texture = <noiseTex>; AddressU = wrap; AddressV = wrap; MinFilter = linear; MagFilter = linear; };

float4 Band(float2 uv : TEXCOORD0) : COLOR0
{
	float2 p = (uv - 0.5) * quadSize;
	p = floor(p / 2.0) * 2.0 + 1.0;                    // the 2x2 art grid
	float r = length(p);
	float d = radius - r;                              // 0 at the front edge, grows inwards
	if (d < 0.0 || d > width)
		return float4(0, 0, 0, 0);
	float band = d / width;                            // 0 front .. 1 back

	float ang = atan2(p.y, p.x);
	float n = tex2D(noiseSampler, float2(ang * 0.6 + seed, r / 140.0 - time * 0.4)).r;
	float keep = (1.0 - band) * 1.25 - n * 0.65;       // the back of the band frays into holes
	if (keep < 0.08)
		return float4(0, 0, 0, 0);

	float glow = tex2D(noiseSampler, float2(ang * 1.7 - seed, r / 60.0 + time * 0.25)).g;
	float3 col = ink * lerp(1.35, 0.6, band) * (0.75 + 0.5 * glow);

	if (d < 2.5)
		col = rim;                                     // a crisp 1-art-pixel front edge
	else if (d < 6.5)
		col = lerp(col, rim, 0.5);                     // lit just behind it
	else if (keep < 0.2)
		col = lerp(col, rim * 0.7, 0.45);              // the rims of the holes catch the light

	float a = alpha * lerp(1.0, 0.75, band);
	return float4(col * a, a);
}

technique Technique1
{
	pass Band
	{
		PixelShader = compile ps_3_0 Band();
	}
}
