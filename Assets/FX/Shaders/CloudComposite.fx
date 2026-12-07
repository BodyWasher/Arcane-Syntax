// A nebula seen through a density surface. Its gradient supplies the rim and directional light.
// Weighted age makes overlapping puffs one volume without an ordering rule.
sampler2D uImage0 : register(s0);
float2 texel;
float4 young, old, rim;
float3 tint;
// 1 = the nebula's brightness is laid out along the material's own old -> young gradient (class colours), 0 = its own colours
float recolor;
float2 skyRepeat, skyOffset;
texture skyTex;
sampler2D skySampler = sampler_state { texture = <skyTex>; AddressU = wrap; AddressV = wrap; MinFilter = point; MagFilter = point; };

float4 Composite(float2 uv : TEXCOORD0) : COLOR0
{
	float4 field = tex2D(uImage0, uv);
	float density = field.a;
	const float surface = 0.22;
	float cover = smoothstep(surface - 0.035, surface + 0.035, density);
	if (cover <= 0.0) return float4(0, 0, 0, 0);
	float age = saturate(field.r / max(density, 0.001));
	float dx = (tex2D(uImage0, uv + float2(texel.x, 0)).a - tex2D(uImage0, uv - float2(texel.x, 0)).a) * 0.5;
	float dy = (tex2D(uImage0, uv + float2(0, texel.y)).a - tex2D(uImage0, uv - float2(0, texel.y)).a) * 0.5;
	float slope = length(float2(dx, dy));
	float depthPixels = max(0.0, density - surface) / max(slope, 0.015);
	float edge = 1.0 - smoothstep(0.4, 1.6, depthPixels);
	float3 normal = normalize(float3(-dx * 9.0, -dy * 9.0, 0.65));
	float light = saturate(dot(normal, normalize(float3(-0.3, -0.65, 0.7))));
	float3 sky = tex2D(skySampler, uv * skyRepeat + skyOffset).rgb * tint;
	if (recolor > 0.0)
	{
		// the nebula texture spans about 0.14..0.95 in brightness, most of it dark: shadows take the body colour, highlights the bright one
		float lum = dot(sky, float3(0.3, 0.59, 0.11));
		float k = smoothstep(0.12, 0.72, lum);
		float3 grad = lerp(old.rgb, young.rgb, k) * lerp(0.8, 1.2, k);
		sky = lerp(sky, grad, recolor);
	}
	float3 col = sky * lerp(0.63, 1.18, light) * lerp(1.08, 0.78, age * age);
	col = lerp(col, old.rgb, age * age * 0.4);
	col = lerp(col, rim.rgb * lerp(0.64, 1.0, light), edge * (1.0 - age * 0.35));
	float opacity = cover * lerp(young.a, old.a, age * age) * (0.72 + 0.28 * saturate(density));
	return float4(col * opacity, opacity);
}
technique Technique1
{
	pass Composite { PixelShader = compile ps_3_0 Composite(); }
}
