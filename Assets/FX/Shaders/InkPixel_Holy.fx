// Ink pixels, Holy: golden light, white stone, little rays.
#include "InkPixel.fxh"


float3 Flow(float h, float v, float s) { return Ramp(saturate(0.35 + h * 0.55 + v * 0.2)); }
float3 Crust(float h, float v, float s) { return lerp(float3(0.75, 0.72, 0.66), float3(1.0, 0.97, 0.9), v) * (0.7 + 0.3 * h) + uMid * 0.15; }
float3 Spark(float h, float v, float s) { return lerp(uCore, float3(1, 1, 1), 0.6) * (0.8 + 0.4 * Flick(s, 10.0)); }

#include "InkPixelMain.fxh"
