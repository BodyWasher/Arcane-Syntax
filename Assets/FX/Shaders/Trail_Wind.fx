// Ink trail, material Wind. Wind: many thin strands along the trail, pale; it tears into wisps.
// Common shape and dissolving: Trail.fxh, TrailMain.fxh.
#include "Trail.fxh"

Look Style(float2 p, float band, float age)
{
	Look L = NewLook();
	float lines = sin(band * 40.0 + NR(p * 0.6) * 6.0) * 0.5 + 0.5;
	float strands = pow(lines, 6.0);
	L.light = 0.15 + 0.9 * strands;
	L.body = Hot(0.5);
	L.rim = 0.9; L.rimColor = Hot(0.85);
	L.erode = NR(float2(p.x * 0.4 - uTime * 0.5, band * 6.0)); L.soft = 0.1;
	L.edge = 0.8; L.edgeColor = Hot(0.7);
	L.dark = 0.0;
	return L;
}

#include "TrailMain.fxh"
