// Ink trail, material Nature. Nature and poison: cell veins, thick glowing sap, drips off the inner edge first.
// Common shape and dissolving: Trail.fxh, TrailMain.fxh.
#include "Trail.fxh"

Look Style(float2 p, float band, float age)
{
	Look L = NewLook();
	float veins = NB(p * 1.1 + float2(uTime * 0.2, 0));
	float blobs = smoothstep(0.4, 0.7, NR(p * 0.9));
	L.light = 0.3 + 0.6 * veins + 0.3 * blobs;
	L.body = lerp(uInk * 0.55, Hot(0.25), veins * 0.6 + blobs * 0.4);
	L.rim = 1.0; L.rimColor = lerp(uInk, float3(1.0, 1.0, 0.6), 0.55);
	L.erode = NR(p * float2(0.6, 0.5)) * 0.85 + NG(p) * 0.15 - (1.0 - band) * 0.12 + 0.08; L.soft = 0.15;
	L.edge = 1.2; L.edgeColor = lerp(uInk, float3(1.0, 1.0, 0.5), 0.5);
	L.dark = 0.25;
	return L;
}

#include "TrailMain.fxh"
