// Impact frame (a hit-stop flash, one or two ticks): the picture goes two-tone - what is dark (sky, night, shadows) turns
// white, what is lit (hero, weapon, glow) turns almost black. uIntensity 0..1 blends it in.
// uProgress 1: the second beat of a three-tone flash instead - the picture in one colour (uColor), the dark deep in it, the lit
// pale and burning.

sampler uImage0 : register(s0);
float3 uColor;
float uOpacity;
float uIntensity;
float uProgress;

float4 Impact(float2 coords : TEXCOORD0) : COLOR0
{
	float3 src = tex2D(uImage0, coords).rgb;
	float k = saturate(uIntensity) * saturate(uOpacity);
	// A finished flash must be an identity pass, even while Terraria retires the filter.
	if (k <= 0.0) return float4(src, 1.0);
	float luma = dot(src, float3(0.299, 0.587, 0.114));
	float lit = smoothstep(0.07, 0.17, luma);
	float3 duo = lerp(float3(1.0, 0.98, 0.94), float3(0.06, 0.03, 0.05), lit);
	float3 mono = lerp(uColor * 0.1, lerp(uColor, float3(1.0, 1.0, 1.0), 0.55), smoothstep(0.04, 0.45, luma));
	float3 col = lerp(duo, mono, saturate(uProgress));
	return float4(lerp(src, col, k), 1.0);
}

technique Technique1
{
	pass Impact { PixelShader = compile ps_2_0 Impact(); }
}
