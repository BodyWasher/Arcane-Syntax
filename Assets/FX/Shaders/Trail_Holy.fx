// Ink trail, material Holy. Light and holiness: a soft radiance, a gold-white core, star glints; melts into sparkles.
// Common shape and dissolving: Trail.fxh, TrailMain.fxh.
#include "Trail.fxh"

Look Style(float2 p, float band, float age)
{
	Look L = NewLook();
	float glow = NR(p * 0.6 - float2(uTime * 0.5, 0));
	L.light = 0.6 + 0.35 * glow;
	L.body = Hot(0.35);
	float g = NG(p * 2.5);
	L.spark = step(0.9, g) * (0.6 + 0.6 * sin(uTime * 10.0 + g * 40.0)) * 1.5;
	L.rim = 1.3; L.rimColor = Hot(0.9);
	L.erode = NG(p * 1.8) * 0.6 + NR(p * 0.6) * 0.4; L.soft = 0.06;
	L.edge = 1.4; L.edgeColor = Hot(0.85);
	L.dark = 0.0;
	return L;
}

#include "TrailMain.fxh"
