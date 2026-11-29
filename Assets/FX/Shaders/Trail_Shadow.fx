// Ink trail, material Shadow. Shadow: a dark middle with darker patches, a bright rim, it parts like smoke.
// Common shape and dissolving: Trail.fxh, TrailMain.fxh.
#include "Trail.fxh"

Look Style(float2 p, float band, float age)
{
	Look L = NewLook();
	float spots = smoothstep(0.45, 0.6, NR(p * 0.8 + 3.1));
	float sheen = NR(p * float2(0.5, 1.0) - float2(uTime * 0.3, 0));
	L.light = 0.3 + 0.25 * sheen - 0.2 * spots;
	L.body = uInk * 0.6;
	L.rim = 1.8; L.rimColor = Hot(0.65);
	L.erode = NR(p * 0.55 - float2(uTime * 0.1, 0)) * 0.7 + NG(p * 1.5) * 0.3; L.soft = 0.2;
	L.edge = 1.0; L.edgeColor = Hot(0.3);
	L.dark = 0.45 + 0.35 * spots;
	return L;
}

#include "TrailMain.fxh"
