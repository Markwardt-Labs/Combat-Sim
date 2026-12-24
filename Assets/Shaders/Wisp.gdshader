shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

#include "res://Assets/Shaders/Effects.gdshaderinc"

// A flame of any color: one card that turns about its axis toward whoever looks, with tongues cut out of rising noise, pale and hot at its root and its own color at the tips. It burns along the second axis of its node, from the node onward, so it can lean and trail as well as stand.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
instance uniform vec4 tint = vec4(1.0, 0.4, 0.1, 0.0);
instance uniform float age = 0.0;
// A seed, how fast the flame climbs, how wide its root is and how much paler than its color its heart burns.
instance uniform vec4 look = vec4(0.0, 1.25, 0.4, 0.6);

void vertex() {
	vec3 base = MODEL_MATRIX[3].xyz;
	vec3 axis = MODEL_MATRIX[1].xyz;
	float width = length(MODEL_MATRIX[0].xyz);
	vec3 world = fx_along(base, axis, VERTEX.y, VERTEX.x, width, CAMERA_POSITION_WORLD);
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(world, 1.0);
}

void fragment() {
	float up = clamp(1.0 - UV.y, 0.0, 1.0);
	float climb = TIME * look.y + look.x;
	float slow = texture(noise_tex, vec2(UV.x * 0.55 + look.x, UV.y * 0.45 + climb)).r;
	float quick = texture(noise_tex, vec2(UV.x * 1.3 - look.x, UV.y * 0.95 + climb * 1.8)).r;
	float across = abs(UV.x - 0.5 + (slow - 0.5) * 0.5 * up);
	float width = mix(look.z, 0.02, pow(up, 1.25));
	float body = 1.0 - smoothstep(width * 0.45, width, across);
	float tongues = smoothstep(up * 1.2 - 0.2, up * 1.2 + 0.22, quick * 0.75 + slow * 0.5);
	float flame = body * tongues * smoothstep(0.0, 0.08, up) * (1.0 - age);
	float heat = flame * (1.0 - up * 0.65);
	float white = max(tint.r, max(tint.g, tint.b));
	ALBEDO = mix(tint.rgb, vec3(white), smoothstep(0.25, 0.85, heat) * look.w);
	PREMUL_ALPHA_FACTOR = flame;
	ALPHA = clamp(tint.a * flame, 0.0, 1.0);
}
