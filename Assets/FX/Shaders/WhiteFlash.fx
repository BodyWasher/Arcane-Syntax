// Hit flash: draws a sprite as a flat white silhouette (SpriteBatch, premultiplied). uWhite 0..1 - how white.
// SpriteBatch with a vertex colour needs the parameter order (color, uv), otherwise the colour does not arrive.

sampler uImage0 : register(s0);
float uWhite;

float4 PS(float4 color : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
	float a = tex2D(uImage0, uv).a * color.a * uWhite;
	return float4(a, a, a, a);
}

technique Technique1
{
	pass Flash
	{
		PixelShader = compile ps_2_0 PS();
	}
}
