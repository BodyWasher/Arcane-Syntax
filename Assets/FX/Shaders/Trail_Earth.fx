// Ink trail, material Earth. Earth: grainy, stepped, dusty; it crumbles into crumbs.
// Common shape and dissolving: Trail.fxh, TrailMain.fxh.
#include "Trail.fxh"

Look Style(float2 p, float band, float age)
{
	Look L = NewLook();
	float grain = NG(p * 2.2);
	float chunks = floor(NR(p * 0.9) * 5.0) / 5.0;
	L.light = 0.3 + 0.4 * chunks + 0.3 * grain;
	L.body = lerp(uInk * 0.6, uInk, chunks);
	L.rim = 1.0; L.rimColor = Hot(0.5);
	L.erode = NG(p * 1.4) * 0.6 + NR(p * 0.7) * 0.4; L.soft = 0.02;
	L.edge = 1.2; L.edgeColor = Hot(0.3);
	L.dark = 0.35;
	return L;
}

#include "TrailMain.fxh"
