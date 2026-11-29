// Ink pixels, Nature: glowing sap, leaf bits, pollen.
#include "InkPixel.fxh"


float3 Flow(float h, float v, float s) { return Ramp(saturate(0.2 + h * 0.5 + v * 0.3)); }
float3 Crust(float h, float v, float s) { return lerp(uDeep * 0.6, uMid * 0.8, v); }
float3 Spark(float h, float v, float s) { return lerp(uCore, float3(1.0, 0.95, 0.6), 0.5) * (0.7 + 0.3 * Flick(s, 6.0)); }

#include "InkPixelMain.fxh"
