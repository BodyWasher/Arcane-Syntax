// Common part of the ink trail shaders (Trail_<Style>.fx). A style file includes this, defines
//   Look Style(float2 p, float band, float age)
// and then includes TrailMain.fxh (the pixel shader and the technique).
//
// The ribbon: uv.x = age along the trail (0 at the blade, 1 at the tail), uv.y = across the blade (0 at the inner end of the
// blade, 1 at its tip). The trail appears as wide as the blade, then leaves a narrower band of light along the tip side
// (uNarrow), and dissolves along the noise from the tail (age) and as a whole (uFade), with a hot border where it is eaten.
// Output is premultiplied: rgb = light, a = how much it covers what is behind (dark materials darken the background).

matrix uTransform;
float uTime;        // seconds
float3 uInk;        // spell color 0..1
float uSeed;        // per swing, so two swings do not dissolve the same way
float uLength;      // trail length along the tip path, px (noise keeps its size in world pixels)
float uWidth;       // blade length covered by the ribbon, px
float uNarrow;      // where the settled band starts across the blade (0 = whole blade, 0.5 = outer half)
float uFade;        // 0..1 extra dissolving of the whole trail
float uSteps;       // light posterize steps (0 = smooth)

texture uNoise;
sampler2D noiseSampler = sampler_state { texture = <uNoise>; AddressU = wrap; AddressV = wrap; MinFilter = linear; MagFilter = linear; MipFilter = none; };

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

// noise channels: R smooth fbm, G fine grain, B cell borders
float NR(float2 p) { return tex2D(noiseSampler, p).r; }
float NG(float2 p) { return tex2D(noiseSampler, p).g; }
float NB(float2 p) { return tex2D(noiseSampler, p).b; }

float3 White() { return float3(1, 1, 1); }
float3 Hot(float k) { return lerp(uInk, White(), k); }

// What a material says about one point of the ribbon.
struct Look
{
	float light;     // body brightness (before the shape)
	float3 body;     // body color
	float rim;       // brightness of the bright edge on the tip side
	float3 rimColor;
	float erode;     // 0..1: low values dissolve first
	float soft;      // how soft the dissolving border is (0.02 crumbly .. 0.2 smoky)
	float edge;      // brightness of the hot border where it dissolves
	float3 edgeColor;
	float dark;      // how much the body darkens the background (0 pure light)
	float spark;     // extra white points (glints, frost), already shaped
};

Look NewLook()
{
	Look L;
	L.light = 0.5; L.body = uInk;
	L.rim = 1.0; L.rimColor = Hot(0.7);
	L.erode = 0.5; L.soft = 0.1;
	L.edge = 1.0; L.edgeColor = Hot(0.5);
	L.dark = 0.0; L.spark = 0.0;
	return L;
}
