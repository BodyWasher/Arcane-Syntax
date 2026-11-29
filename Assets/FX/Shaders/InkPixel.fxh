// Ink pixels (Core/Visuals/InkPixels.cs): a swarm of single art pixels. A pixel has no colour of its own:
// it is one texel of its material's pattern (s0, InkPixelAtlas.png, the pattern drifting under it), coloured here by its kind and
// by how hot it still is. The vertex colour carries the particle: r - heat (1 just born .. 0 cold), g - kind (0 flow, 0.5 crust,
// 1 spark), b - its own random, a - opacity. The palette comes from the spell's colour (uDeep, uMid, uCore).
// Light (flow, sparks) comes out premultiplied with a low alpha, so it adds; the crust is solid.
// A material file defines Flow / Crust / Spark (float h, float v, float s) -> float3, may set FLOW_ALPHA / CRUST_ALPHA /
// GLOW before including InkPixelMain.fxh. The technique is the molten pixels of Starborn's blade boss (the user's mod).

sampler uImage0 : register(s0);
float time;
float3 uDeep;
float3 uMid;
float3 uCore;

// heat ramp from the spell colour: dark, deep, mid, core, white only at the very hottest
float3 Ramp(float h)
{
	float3 c = lerp(uDeep * 0.4, uDeep, saturate(h * 4.0));
	c = lerp(c, uMid, saturate(h * 4.0 - 1.0));
	c = lerp(c, uCore, saturate(h * 4.0 - 2.0));
	return lerp(c, float3(1.0, 0.97, 0.92), saturate(h * 6.0 - 5.0));
}

// a flicker at the particle's own pace
float Flick(float s, float speed)
{
	return 0.55 + 0.45 * sin(time * (speed + s * 25.0) + s * 60.0);
}
