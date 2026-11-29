// Orbital Strike lightning: a stroke texture (BoltLine.png: sharp core, soft body, crackle along it) laid on a ribbon of
// vertices, light added to the picture. uv.x along the ribbon (the texture scrolls along it), uv.y across, 0 .. 1.
// How the colour is made: the mod's ink-sprite recipe (the one that tints the grey
// Slash blade, Boulder and Spear art): the dark half of the texture takes the spell colour, deepened; the light half climbs
// from the colour towards white, reaching pure white only at the very top (uWhite 0 keeps it all in colour - the glow pass).
// The vertex colour's alpha carries the fade along the bolt and over its life.

matrix uTransform;
float uTime;
float uAlongTiles;        // how many texture lengths along the ribbon
float uWhite;       // 0 .. 1: how far the bright half climbs to white
float uGain;        // light strength
float3 uInk;

texture uLine;
sampler2D lineSampler : register(s1) = sampler_state { texture = <uLine>; AddressU = wrap; AddressV = clamp; MinFilter = linear; MagFilter = linear; };

struct VSIn { float4 Position : POSITION0; float4 Color : COLOR0; float2 UV : TEXCOORD0; };
struct VSOut { float4 Position : POSITION0; float4 Color : COLOR0; float2 UV : TEXCOORD0; };

VSOut VS(VSIn input)
{
	VSOut o;
	o.Position = mul(input.Position, uTransform);
	o.Color = input.Color;
	o.UV = input.UV;
	return o;
}

float4 PS(VSOut input) : COLOR0
{
	float v = tex2D(lineSampler, float2(input.UV.x * uAlongTiles - uTime, input.UV.y)).r;
	float t = smoothstep(0.5, 0.95, v);
	float3 dark = uInk * (0.25 + 0.75 * v) * 0.85;
	float3 lit = lerp(uInk, float3(1.0, 1.0, 1.0), (0.35 + 0.65 * t) * uWhite);
	float3 col = lerp(dark, lit, t) * v * uGain;
	return float4(col * input.Color.a, 0.0);
}

technique Technique1
{
	pass Bolt
	{
		VertexShader = compile vs_3_0 VS();
		PixelShader = compile ps_3_0 PS();
	}
}
