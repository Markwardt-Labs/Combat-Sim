shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, depth_test_disabled, cull_front, shadows_disabled, fog_disabled;

#include "res://Assets/Shaders/Effects.gdshaderinc"

// What a blow leaves on the ground: rings that run outward over the wet stone, a glow that dies down, a scorched patch with embers in its cracks. It is drawn as a box and laid onto whatever ground the eye finds inside it, so it follows every slope and step without a mesh of its own.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
instance uniform vec4 tint = vec4(1.0, 1.0, 1.0, 0.0);
instance uniform float age = 0.0;
// How thick the ring is (none without), how much glow fills the patch, a seed, and how strongly veins glow in it.
instance uniform vec4 look = vec4(0.1, 0.0, 0.0, 0.0);

void fragment() {
	vec3 place = fx_behind(texture(depth_tex, SCREEN_UV).r, SCREEN_UV, INV_PROJECTION_MATRIX, INV_VIEW_MATRIX);
	vec3 local = fx_within(place, MODEL_MATRIX);
	float reach = length(local.xz);
	float inside = step(reach, 1.0) * (1.0 - smoothstep(0.6, 1.0, abs(local.y))) * fx_level(place);
	float haze = exp(-distance(place, CAMERA_POSITION_WORLD) * 0.012);
	float around = atan(local.z, local.x) / TAU;
	float rim = mix(0.12, 0.92, 1.0 - pow(clamp(1.0 - age, 0.0, 1.0), 3.0));
	float thick = max(look.x * (0.35 + 0.65 * rim) * mix(1.0, 0.45, age), 0.0005);
	float grain = texture(noise_tex, vec2(around * 4.0 + look.z, reach * 0.8 - age * 0.3)).r;
	float line = 1.0 - smoothstep(thick * 0.4, thick, abs(reach - rim));
	float second = (1.0 - smoothstep(thick * 0.2, thick * 0.55, abs(reach - rim * 0.74))) * 0.22;
	float third = (1.0 - smoothstep(thick * 0.15, thick * 0.4, abs(reach - rim * 0.5))) * 0.08;
	float ring = (line + second + third) * smoothstep(0.15, 0.5, grain + (1.0 - age) * 0.3) * (0.4 + grain * 1.2) * step(0.001, look.x);
	float spot = texture(noise_tex, local.xz * 0.35 + look.z).r;
	float patch_shape = 1.0 - smoothstep(0.35, 1.0, reach + (spot - 0.5) * 0.5);

	// The cracks keep their width whatever the size of the patch, and only some of them glow, hottest near the middle.
	float fine = texture(noise_tex, place.xz * 0.19 - look.z).r;
	float some = texture(noise_tex, place.xz * 0.07 + look.z * 1.7).r;
	float veins = pow(max(1.0 - abs(fine - 0.5) * 2.0, 0.0), 10.0) * smoothstep(0.3, 0.6, some) * patch_shape * (1.0 - 0.7 * reach);
	float quick = (1.0 - age) * (1.0 - age);
	float heat = pow(clamp(1.0 - age, 0.0, 1.0), 4.0);
	float lit = 1.0 - smoothstep(0.0, 1.0, reach);
	float glow = ring * quick * 1.3 + lit * lit * look.y * quick * 0.7 + veins * look.w * heat * 3.0;
	float cover = tint.a * patch_shape * (0.6 + 0.4 * spot) * (1.0 - smoothstep(0.6, 1.0, age));
	ALBEDO = tint.rgb * glow * inside * haze;
	ALPHA = clamp(cover * inside * haze, 0.0, 1.0);
}
