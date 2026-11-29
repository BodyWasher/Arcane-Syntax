// Ink trail, material Fire. Fire: flame tongues licking along the trail, a white-hot core, burns out into smoke with a glowing border.
// Common shape and dissolving: Trail.fxh, TrailMain.fxh.
#include "Trail.fxh"

Look Style(float2 p, float band, float age)
{
	Look L = NewLook();
	float2 q = p + float2(uTime * 1.4, 0);
	float n1 = NR(q * float2(0.8, 1.2));
	float n2 = NR(q * 1.7 + n1);
	float tongues = smoothstep(0.35, 0.75, n2 + band * 0.35);
	float heat = saturate(band * 0.6 + tongues * 0.5 - age * 0.7);
	float3 smoke = uInk * 0.22;
	float3 yellow = lerp(uInk, float3(1.0, 0.9, 0.5), 0.6);
	L.body = heat < 0.5 ? lerp(smoke, uInk, heat * 2.0) : lerp(uInk, yellow, heat * 2.0 - 1.0);
	L.light = 0.45 + 0.9 * tongues;
	L.rim = 1.2; L.rimColor = lerp(yellow, White(), 0.6);
	L.erode = n2 * 0.8 + NG(p * 2.0) * 0.2; L.soft = 0.08;
	L.edge = 1.7; L.edgeColor = lerp(uInk, float3(1.0, 0.75, 0.3), 0.6);
	L.dark = 0.3 * age;
	return L;
}

#include "TrailMain.fxh"
