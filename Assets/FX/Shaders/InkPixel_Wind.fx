// Ink pixels, Wind: a whirl of the spell colour, dust, pale strokes.
#include "InkPixel.fxh"


#define GLOW 0.3
float3 Flow(float h, float v, float s) { return lerp(uMid, uCore, v) * (0.6 + 0.5 * h); }
float3 Crust(float h, float v, float s) { return lerp(uDeep * 0.5 + 0.15, uMid * 0.6 + 0.2, v); }
float3 Spark(float h, float v, float s) { return lerp(uCore, float3(1, 1, 1), 0.5) * (0.3 + 0.7 * v) * Flick(s, 18.0); }

#include "InkPixelMain.fxh"
