// Ink trail, material Blood. Blood: a dark thick body, a bright scarlet rim, slow streaks running across.
// Common shape and dissolving: Trail.fxh, TrailMain.fxh.
#include "Trail.fxh"

Look Style(float2 p, float band, float age)
{
	Look L = NewLook();
	float thick = NR(p * float2(0.5, 1.6));
	L.light = 0.25 + 0.35 * thick;
	L.body = uInk * 0.5;
	L.rim = 1.6; L.rimColor = lerp(uInk, float3(1.0, 0.7, 0.7), 0.35);
	L.erode = NR(p * float2(0.4, 1.4) + float2(0, uTime * 0.15)); L.soft = 0.12;
	L.edge = 1.3; L.edgeColor = Hot(0.2);
	L.dark = 0.55;
	return L;
}

#include "TrailMain.fxh"
