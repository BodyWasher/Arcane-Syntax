// Singularity: the orb on a square quad (uv 0..1 both ways), premultiplied: rgb = light added, a = how much of the
// background it hides. The quad is several times the disc: the glow spreads out and reaches 0 at its edge.
//   disc   black, fully covering, with a soft inner edge
//   rim    a thin white-hot ring right on the disc's edge, coloured by the spell further out (an ink ramp, M3)
//   swirl  the glow outside the rim is broken into arms by noise sampled in a spiral (angle + log radius), turning over
//          time; `spin` (0..1) makes it turn faster and brighter while it pulls things in
// Every term fades to zero on its own (no cut-offs).

float time;
float alpha;
float disc;     // the disc's radius as a share of the quad's half (0..1)
float spin;     // 0 calm .. 1 pulling hard (also sets the turning speed: keep it steady)
float pulse;    // 0..1 a brightness pulse on each hit (brightness only, never the turn)
float seed;
float3 ink;

texture noiseTex;
sampler2D noiseSampler : register(s1) = sampler_state { texture = <noiseTex>; AddressU = wrap; AddressV = wrap; MinFilter = linear; MagFilter = linear; };

float N(float2 p) { return tex2D(noiseSampler, p).r; }

float4 PS(float4 vc : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
	float2 p = (uv - 0.5) * 2.0;
	float r = length(p);
	float a = atan2(p.y, p.x) / 6.2831853;   // -0.5 .. 0.5

	// spiral coordinates: arms wind inward as the angle turns
	float lr = log(max(r, 0.001) / disc);
	float turn = time * (0.12 + 0.5 * spin);
	float arm1 = N(float2(a * 3.0 + lr * 0.55 - turn + seed, lr * 0.25 + time * 0.05));
	float arm2 = N(float2(a * 5.0 + lr * 0.9 - turn * 1.6 + seed * 1.7, lr * 0.4 - time * 0.07));
	float swirl = saturate(arm1 * 0.65 + arm2 * 0.5 - 0.2);

	float out1 = max(r - disc, 0.0) / max(1.0 - disc, 0.001);   // 0 at the rim .. 1 at the quad's edge
	float inside = 1.0 - smoothstep(disc * 0.9, disc, r);

	// the rim: a thin hot ring, a wider coloured band
	float ring = exp(-pow((r - disc) / (disc * 0.07 + 0.004), 2.0));
	float band = exp(-pow((r - disc) / (disc * 0.3 + 0.01), 2.0));
	// the glow outside, broken into arms, fading to the quad's edge
	// one glow for the whole orb (no separate glow sprite under it): strongest at the rim, smoothly to 0 at the quad's edge
	float halo = pow(1.0 - saturate(out1), 2.6) * (0.45 + 0.8 * swirl) * (0.7 + 0.5 * spin) * (1.0 + 0.6 * pulse);
	// a faint glow just inside the edge, so the disc is not a flat sticker
	float lip = exp(-pow((disc - r) / (disc * 0.12 + 0.003), 2.0)) * inside;

	float3 white = float3(1.0, 0.98, 0.96);
	float3 pale = lerp(ink, white, 0.45);
	float3 deep = ink * 0.6 + float3(0.04, 0.0, 0.06);
	float3 col = ring * white * (1.1 + 0.4 * pulse) + band * pale * (0.55 + 0.3 * pulse) + halo * lerp(ink, deep, saturate(out1 * 1.5)) + lip * ink * 0.35;
	col *= 1.0 - inside * (1.0 - lip);   // the disc itself stays black

	float edge = smoothstep(1.0, 0.75, r);
	float cover = inside * edge;   // only the disc hides the background: a cover around it darkens what lies under it and cuts a ring
	return float4(col * edge, cover) * alpha * vc.a;
}

technique Technique1
{
	pass Core
	{
		PixelShader = compile ps_3_0 PS();
	}
}
