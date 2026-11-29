// Ink trail, material Frost. Frost: faceted shards, a white frosty rim, twinkling rime; it breaks apart along cracks.
// Common shape and dissolving: Trail.fxh, TrailMain.fxh.
#include "Trail.fxh"

Look Style(float2 p, float band, float age)
{
	Look L = NewLook();
	float cell = NB(p * 0.9);
	float facet = floor(NR(p * 0.7) * 4.0) / 4.0;
	L.light = 0.35 + 0.45 * facet + 0.7 * cell;
	L.body = lerp(uInk, White(), 0.2 + 0.4 * cell);
	float tw = NG(p * 3.0 + floor(uTime * 8.0) * 0.37);
	L.spark = step(0.93, tw) * 1.6;
	L.rim = 1.3; L.rimColor = lerp(uInk, White(), 0.85);
	L.erode = NR(p * 0.6) * 0.5 + (1.0 - cell) * 0.5; L.soft = 0.03;
	L.edge = 1.1; L.edgeColor = Hot(0.8);
	L.dark = 0.1;
	return L;
}

#include "TrailMain.fxh"
