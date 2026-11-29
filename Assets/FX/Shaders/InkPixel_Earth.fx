// Ink pixels, Earth: hot sand, stone chips, crumbs.
#include "InkPixel.fxh"


float3 Flow(float h, float v, float s) { return Ramp(saturate(0.15 + h * 0.6 + v * 0.25)); }
float3 Crust(float h, float v, float s) { return lerp(float3(0.16, 0.13, 0.10), float3(0.35, 0.30, 0.24), v) + uMid * 0.15 * v + Ramp(h * 0.5) * v * saturate(h * 2.0 - 1.0); }
float3 Spark(float h, float v, float s) { return lerp(float3(0.5, 0.42, 0.3), uCore, h) * (0.8 + 0.2 * v); }

#include "InkPixelMain.fxh"
