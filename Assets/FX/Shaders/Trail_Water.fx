// Ink trail, material Water. Water: waves running along the trail, highlights on the crests, a foamy border; it spreads out.
// Common shape and dissolving: Trail.fxh, TrailMain.fxh.
#include "Trail.fxh"

Look Style(float2 p, float band, float age)
{
	Look L = NewLook();
	float wave = sin(p.x * 6.0 - uTime * 5.0 + NR(p * 0.5) * 4.0) * 0.5 + 0.5;
	float crest = smoothstep(0.75, 0.95, wave) * band;
	L.light = 0.45 + 0.35 * wave + 0.7 * crest;
	L.body = lerp(uInk * 0.8, Hot(0.5), crest);
	L.rim = 1.0; L.rimColor = Hot(0.85);
	L.erode = NR(p * float2(0.6, 1.5) + float2(-uTime * 0.3, 0)); L.soft = 0.15;
	L.edge = 1.3; L.edgeColor = Hot(0.9);
	L.dark = 0.15;
	return L;
}

#include "TrailMain.fxh"
