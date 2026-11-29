// Ink trail, material Arcane. Pure magic: even light with streaks flowing back from the blade.
// Common shape and dissolving: Trail.fxh, TrailMain.fxh.
#include "Trail.fxh"

Look Style(float2 p, float band, float age)
{
	Look L = NewLook();
	float flow = NR(float2(p.x * 1.0 - uTime * 0.6, p.y * 0.5));
	float streak = smoothstep(0.55, 0.8, NR(p * float2(0.6, 2.5) - float2(uTime * 0.8, 0)));
	L.light = 0.5 + 0.25 * flow + 0.6 * streak;
	L.body = lerp(uInk, Hot(0.4), streak * 0.5);
	L.rim = 1.1; L.rimColor = Hot(0.75);
	L.erode = NR(p * 0.8) * 0.75 + NG(p * 2.0) * 0.25; L.soft = 0.12;
	L.edge = 1.2; L.edgeColor = Hot(0.5);
	L.dark = 0.08;
	return L;
}

#include "TrailMain.fxh"
