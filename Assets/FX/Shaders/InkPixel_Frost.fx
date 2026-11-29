// Ink pixels, Frost: meltwater, ice crumbs with bright facets, frost glints.
#include "InkPixel.fxh"


#define GLOW 0.25
float3 Flow(float h, float v, float s) { return lerp(uMid, uCore, v) * (0.6 + 0.4 * h); }
float3 Crust(float h, float v, float s) { return lerp(uMid * 0.45, uCore, v * 0.8) + float3(1, 1, 1) * pow(v, 4.0) * 0.5; }
float3 Spark(float h, float v, float s) { return lerp(uCore, float3(1, 1, 1), 0.7) * (0.4 + 0.8 * Flick(s, 14.0) * step(0.4, v + h * 0.3)); }

#include "InkPixelMain.fxh"
