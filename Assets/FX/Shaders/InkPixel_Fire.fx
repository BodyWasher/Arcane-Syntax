// Ink pixels, Fire: melt, slag with glowing veins, flickering sparks.
#include "InkPixel.fxh"


float3 Flow(float h, float v, float s) { return Ramp(saturate(0.2 + h * 0.65 + v * 0.3)); }
float3 Crust(float h, float v, float s) { return lerp(float3(0.10, 0.035, 0.03), float3(0.24, 0.08, 0.05), v) + Ramp(h * 0.6) * v * saturate(h * 2.0); }
float3 Spark(float h, float v, float s) { return Ramp(saturate(0.15 + h * 0.9 + v * 0.15)) * (0.8 + 0.5 * Flick(s, 20.0) * v); }

#include "InkPixelMain.fxh"
