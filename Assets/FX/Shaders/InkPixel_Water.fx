// Ink pixels, Water: streams, dark water, bright splashes.
#include "InkPixel.fxh"


#define FLOW_ALPHA 0.75
#define GLOW 0.2
float3 Flow(float h, float v, float s) { return lerp(uDeep, uCore, saturate(v * 0.7 + h * 0.3)); }
float3 Crust(float h, float v, float s) { return uDeep * (0.5 + 0.5 * v) + uMid * 0.15 * h; }
float3 Spark(float h, float v, float s) { return lerp(uMid, float3(1, 1, 1), 0.7) * (0.6 + 0.5 * Flick(s, 16.0)); }

#include "InkPixelMain.fxh"
