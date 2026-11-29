// Ink pixels, Shadow: smoke-light, soot, embers of the spell colour.
#include "InkPixel.fxh"


float3 Flow(float h, float v, float s) { return lerp(uDeep, uMid, v) * (0.7 + 0.5 * h); }
float3 Crust(float h, float v, float s) { return float3(0.04, 0.03, 0.06) + uDeep * 0.3 * v; }
float3 Spark(float h, float v, float s) { return Ramp(saturate(0.3 + h * 0.6)) * (0.7 + 0.5 * Flick(s, 14.0)); }

#include "InkPixelMain.fxh"
