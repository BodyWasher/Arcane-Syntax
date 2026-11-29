// Sentence: the judgement blade that falls on the target (drawn on ribbons, no sprite).
// The ribbon is twice as wide as the blade: the inner half is the blade's body, the outer half is where the flame licks.
//   uv.x = 0 at the pommel .. 1 at the point (for the crossguard: 0 .. 1 from one end to the other), uv.y = across, 0 .. 1.
// Techniques (one pass each):
//   Blade - premultiplied (AlphaBlend): a white-gold body with a darker fuller down the middle of the blade, a thin crimson edge,
//           crimson-gold flame streaming back toward the pommel and licking past the edges. ghost = 1: an afterimage, flame only.
//   Bloom - the glow round it on a wider ribbon (light only, alpha 0).
// Everything reaches 0 at the ribbon's edges and tapers at its ends (no "box").

matrix uTransform;
float uTime;      // seconds
float uAlpha;     // whole opacity
float uLen;       // ribbon length, px (patterns keep their size)
float uGhost;     // 0 the blade, 1 an afterimage
float uSpeed;     // 0 still .. 1 falling fast: the flame streams harder
float uFuller;    // where the blade proper starts along the ribbon (the fuller and the edge only there); > 1 for the guard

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

float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

float Noise(float2 p)
{
	float2 i = floor(p), f = frac(p);
	f = f * f * (3.0 - 2.0 * f);
	return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}

float Fbm(float2 p) { return Noise(p) * 0.55 + Noise(p * 2.07) * 0.3 + Noise(p * 4.21) * 0.15; }

// judgement fire: deep crimson .. scarlet .. gold .. white
float3 Fire(float h)
{
	h = saturate(h);
	float3 c = lerp(float3(0.45, 0.03, 0.05), float3(0.95, 0.16, 0.12), smoothstep(0.0, 0.35, h));
	c = lerp(c, float3(1.0, 0.72, 0.32), smoothstep(0.35, 0.72, h));
	return lerp(c, float3(1.0, 0.97, 0.86), smoothstep(0.72, 1.0, h));
}

float4 PSBlade(VSOut input) : COLOR0
{
	float u = input.UV.x, s = input.UV.y * 2.0 - 1.0, v = abs(s);
	float cv = v / 0.5;   // 0 the middle .. 1 the blade's edge
	float isBlade = step(uFuller, u);
	float body = smoothstep(1.0, 0.8, cv) * (1.0 - uGhost);
	float3 bodyCol = lerp(float3(1.0, 0.8, 0.42), float3(1.0, 0.97, 0.88), smoothstep(0.95, 0.2, cv));
	// fuller: a darker gold groove down the middle, fading out before the point
	float fuller = isBlade * smoothstep(0.22, 0.05, cv) * smoothstep(0.92, 0.6, u);
	bodyCol = lerp(bodyCol, float3(0.85, 0.55, 0.22), fuller * 0.55);
	// a thin crimson edge just inside the body's border
	float edge = isBlade * exp(-pow((cv - 0.86) / 0.07, 2.0));
	bodyCol = lerp(bodyCol, float3(0.95, 0.2, 0.15), edge * 0.8);
	// a slow shimmer running down the blade
	bodyCol *= 0.92 + 0.08 * sin(u * uLen * 0.06 - uTime * 9.0);

	// the flame: noise streaming back toward the pommel and out of the edges, licking past them
	float run = uTime * (2.5 + 7.0 * uSpeed);
	float n = Fbm(float2(u * uLen * 0.03 + run, s * 2.8 - uTime * 1.5));
	float reach = 0.42 + 0.5 * n;
	float flame = saturate((reach - v) / max(0.08, reach - 0.24)) * smoothstep(1.0, 0.78, v);
	flame *= smoothstep(0.02, 0.12, u) * smoothstep(1.0, 0.93, u);
	float heat = flame * (0.45 + 0.6 * n) + (1.0 - cv) * 0.2;
	float3 fireCol = Fire(heat + uSpeed * 0.12) * flame * (0.9 + 0.6 * uSpeed);
	fireCol = lerp(fireCol, fireCol * float3(1.0, 0.55, 0.5), uGhost);

	float a = body * 0.95 * uAlpha * input.Color.a;
	float3 rgb = bodyCol * a + fireCol * uAlpha * input.Color.a * (1.0 - 0.4 * uGhost);
	return float4(rgb, a);
}

float4 PSBloom(VSOut input) : COLOR0
{
	float u = input.UV.x, v = abs(input.UV.y * 2.0 - 1.0);
	float across = pow(smoothstep(1.0, 0.0, v), 2.0);
	float along = smoothstep(0.0, 0.15, u) * smoothstep(1.0, 0.85, u);
	float3 c = lerp(float3(0.9, 0.18, 0.12), float3(1.0, 0.7, 0.35), across) * across * along * (0.4 + 0.35 * uSpeed);
	return float4(c * uAlpha * input.Color.a, 0.0);
}

technique Blade
{
	pass Blade
	{
		VertexShader = compile vs_3_0 VS();
		PixelShader = compile ps_3_0 PSBlade();
	}
}

technique Bloom
{
	pass Bloom
	{
		VertexShader = compile vs_3_0 VS();
		PixelShader = compile ps_3_0 PSBloom();
	}
}
