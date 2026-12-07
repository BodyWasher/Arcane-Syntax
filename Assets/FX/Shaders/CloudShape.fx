// A compact contribution to an additive density field. R = density * age, A = density.
// Individual puffs have no hard outline. Only the summed field acquires a visible surface in CloudComposite.
sampler2D uImage0 : register(s0);
texture noiseTex;
sampler2D noiseSampler = sampler_state { texture = <noiseTex>; AddressU = wrap; AddressV = wrap; MinFilter = linear; MagFilter = linear; };

float4 Shape(float4 data : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
	float age = data.r;
	float2 p = (uv - 0.5) * 2.0;
	float support = saturate(1.0 - dot(p, p));
	float2 sampleAt = p * 0.73 + data.g * float2(7.3, 11.9);
	float grain = tex2D(noiseSampler, sampleAt).r;
	// Hold the central mass while wisps thin, then evaporate the whole contribution.
	float mass = 1.65 * support * support * lerp(0.62, 1.12, grain);
	float evaporation = 1.0 - smoothstep(0.32, 1.0, age);
	float density = mass * evaporation;
	return float4(density * age, 0, 0, density);
}
technique Technique1
{
	pass Shape { PixelShader = compile ps_3_0 Shape(); }
}
