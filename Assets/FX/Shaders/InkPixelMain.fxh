// Pixel shader and technique of the ink pixels; included after the material's Flow / Crust / Spark.
#ifndef FLOW_ALPHA
#define FLOW_ALPHA 0.85
#endif
#ifndef CRUST_ALPHA
#define CRUST_ALPHA 1.0
#endif
#ifndef GLOW
#define GLOW 0.45
#endif

float4 Pixel(float4 c : COLOR0, float2 uv : TEXCOORD0) : COLOR0   // colour first: with SpriteBatch the vertex colour arrives only in this order
{
	float v = tex2D(uImage0, uv).r;
	float h = c.r, kind = c.g, s = c.b, a = c.a;
	float isFlow = step(kind, 0.25), isSpark = step(0.75, kind), isCrust = 1.0 - isFlow - isSpark;
	float3 col = Flow(h, v, s) * isFlow + Crust(h, v, s) * isCrust + Spark(h, v, s) * isSpark;
	// light: a touch brighter than its colour, the more the hotter
	col *= 1.0 + (isFlow + isSpark) * GLOW * h;
	float alpha = a * (isCrust * CRUST_ALPHA + (isFlow + isSpark) * FLOW_ALPHA);
	return float4(col * a, alpha);
}

technique Technique1
{
	pass Pixel { PixelShader = compile ps_3_0 Pixel(); }
}
