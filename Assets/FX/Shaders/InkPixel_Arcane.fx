// Ink pixels, Arcane: flowing magic, dark ink crust with glowing veins, glitter.
#include "InkPixel.fxh"


float3 Flow(float h, float v, float s) { return Ramp(saturate(0.2 + h * 0.65 + v * 0.3)) * (0.9 + 0.15 * sin(time * 3.0 + s * 6.0)); }
float3 Crust(float h, float v, float s) { return lerp(uDeep * 0.25, uDeep * 0.6, v) + Ramp(h * 0.6) * v * saturate(h * 2.0); }
float3 Spark(float h, float v, float s) { return Ramp(saturate(0.15 + h * 0.9 + v * 0.15)) * (0.8 + 0.5 * Flick(s, 20.0) * v); }

#include "InkPixelMain.fxh"
