// Ink pixels, Blood: running blood, dark clots, gleaming drops.
#include "InkPixel.fxh"


#define GLOW 0.3
float3 Flow(float h, float v, float s) { return Ramp(saturate(0.15 + h * 0.5 + v * 0.3)); }
float3 Crust(float h, float v, float s) { return uDeep * (0.3 + 0.5 * v) + uMid * 0.2 * h; }
float3 Spark(float h, float v, float s) { return Ramp(saturate(0.4 + h * 0.5)) * (0.7 + 0.4 * Flick(s, 12.0)); }

#include "InkPixelMain.fxh"
