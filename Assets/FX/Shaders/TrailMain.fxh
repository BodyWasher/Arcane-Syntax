// Pixel shader and technique of the ink trail; included after the style's Look Style(float2 p, float band, float age).

float Posterize(float x)
{
	float q = floor(x * uSteps + 0.5) / max(uSteps, 1.0);
	return lerp(x, q, step(0.5, uSteps));
}

float4 PS(VSOut input) : COLOR0
{
	float age = saturate(input.UV.x);
	float y = saturate(input.UV.y);

	// appears as wide as the blade, quickly settles into a narrower band along the tip side, and comes to a point at both
	// old ends: toward the tail (age) and at the very start of the strike (vertex color r: 0 there, 1 after ~1.5 ticks)
	float innerEdge = lerp(0.0, uNarrow, smoothstep(0.0, 0.12, age));
	innerEdge = lerp(innerEdge, 1.0, smoothstep(0.5, 1.0, age));
	innerEdge = lerp(1.0, innerEdge, input.Color.r);
	// vertex color g: the same point at the head once the strike is over (the frozen head is not a straight cut)
	innerEdge = lerp(1.0, innerEdge, input.Color.g);
	float band = saturate((y - innerEdge) / max(1.0 - innerEdge, 0.001));
	float inBand = smoothstep(innerEdge - 0.02, innerEdge + 0.04, y);

	// noise in world pixels, snapped to 2 px so it reads as pixel art
	float2 px = floor(float2(age * uLength, y * uWidth) * 0.5) * 2.0;
	float2 p = px / 96.0 + float2(uSeed, uSeed * 0.37);

	Look L = Style(p, band, age);

	// zero at both edges across; brighter while fresh
	float shape = smoothstep(0.0, 0.5, band) * smoothstep(1.0, 0.86, band) * inBand;
	float rimMask = smoothstep(0.6, 0.9, band) * smoothstep(1.0, 0.92, band) * inBand;
	float fresh = 1.0 - smoothstep(0.0, 0.3, age);

	// dissolving: the threshold rises with age (slowly while fresh, faster toward the tail) and with the whole trail's
	// fade after the strike; low erode values go first. The border is softer than the material says, and softens further
	// while the whole trail fades, so it blurs away instead of tearing
	float thr = pow(age, 1.6) * 1.2 - 0.25 + uFade * 1.35;
	float soft = L.soft * 1.4 + 0.04 + uFade * 0.25;
	float alive = smoothstep(thr, thr + soft, L.erode);
	float border = alive * (1.0 - smoothstep(0.0, 0.08 + soft * 0.5, L.erode - thr)) * shape * step(0.02, age) * (1.0 - uFade);

	float bodyLight = Posterize(shape * L.light * (0.8 + 0.6 * fresh)) * alive;
	float rimLight = Posterize(rimMask * L.rim * (0.7 + 0.5 * fresh)) * alive;
	float edgeLight = Posterize(border * L.edge);
	float sparkLight = L.spark * shape * alive;

	float3 rgb = L.body * bodyLight + L.rimColor * rimLight + L.edgeColor * edgeLight + White() * sparkLight;
	float a = saturate(L.dark * shape * alive);
	float k = input.Color.a * (1.0 - uFade * uFade * 0.6);
	return float4(rgb * k, a * k);
}

technique Technique1
{
	pass Trail
	{
		VertexShader = compile vs_3_0 VS();
		PixelShader = compile ps_3_0 PS();
	}
}
