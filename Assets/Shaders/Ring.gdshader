shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

// A ring of force that widens from a blow: a thin line of light that is thick on one side and a hair on the other, breaks into arcs as it goes and glows only outward, so that it never shades inward like the rim of a ball. It lies in the plane of its node, which whoever makes it turns to the eye or lays flat.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
instance uniform vec4 tint = vec4(1.0, 1.0, 1.0, 0.0);
instance uniform float age = 0.0;
// Where the ring starts as a share of its full reach, how thick its line is, a seed, and how much light fills its inside.
instance uniform vec4 look = vec4(0.2, 0.12, 0.0, 0.2);

void fragment() {
	vec2 at = (UV - 0.5) * 2.0;
	float reach = length(at);
	float around = atan(at.y, at.x) / TAU;
	float young = clamp(1.0 - age, 0.0, 1.0);
	float rim = mix(look.x, 0.94, 1.0 - pow(young, 3.0));

	float grain = texture(noise_tex, vec2(around * 2.0 + look.z, look.z * 1.7 + age * 0.3)).r;
	float fine = texture(noise_tex, vec2(around * 7.0 - look.z, look.z + age * 0.2)).r;

	// The line keeps its share of the ring as the ring grows, or a small ring would be a blot and a wide one a hair.
	float thick = max(look.y * (0.3 + 0.7 * rim) * mix(1.0, 0.45, age) * (0.15 + 0.95 * grain), 0.0015);
	float off = reach - rim;
	float line = 1.0 - smoothstep(thick * 0.45, thick, abs(off));
	float glow = off > 0.0 ? exp(-off / (thick * 2.5)) * 0.22 : 0.0;
	float whole = smoothstep(0.22, 0.5, grain * 0.6 + fine * 0.55 + young * 0.4 - 0.12);
	float inside = reach < rim ? pow(reach / max(rim, 0.001), 6.0) * young : 0.0;
	float shape = ((line + glow) * whole * 1.5 + inside * look.w) * young * young;
	ALBEDO = tint.rgb;
	PREMUL_ALPHA_FACTOR = shape;
	ALPHA = clamp(tint.a * shape, 0.0, 1.0);
}
