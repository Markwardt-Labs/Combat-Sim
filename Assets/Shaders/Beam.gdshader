shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

#include "res://Assets/Shaders/Effects.gdshaderinc"

// A shaft of light that stands on its place: a column that comes down as a judgement or rises from one who is healed, or, with its line broken by noise, a bolt of lightning. It runs along the second axis of its node, from the node onward, and turns about that axis toward whoever looks.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
instance uniform vec4 tint = vec4(1.0, 1.0, 1.0, 0.0);
instance uniform float age = 0.0;
// How jagged the line is (none makes a column), a seed, how fast the light streams along it and how much of its far end fades.
instance uniform vec4 look = vec4(0.0, 0.0, 1.0, 0.5);

void vertex() {
	vec3 base = MODEL_MATRIX[3].xyz;
	vec3 axis = MODEL_MATRIX[1].xyz;
	float width = length(MODEL_MATRIX[0].xyz);
	vec3 world = fx_along(base, axis, VERTEX.y, VERTEX.x, width, CAMERA_POSITION_WORLD);
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(world, 1.0);
}

void fragment() {
	float up = 1.0 - UV.y;
	float across = (UV.x - 0.5) * 2.0;
	float fade = (1.0 - age) * (1.0 - age);
	float far_end = 1.0 - smoothstep(1.0 - look.w, 1.0, up);
	float border = 1.0 - smoothstep(0.75, 1.0, abs(across));
	float shape;

	if (look.x > 0.0) {
		// A bolt jumps to a new path many times a second and is pinned where it strikes.
		float jump = floor(TIME * 28.0) * 0.173;
		float wander = (texture(noise_tex, vec2(up * 0.9 + look.y, look.y * 3.1 + jump)).r - 0.5) * 2.0
			+ (texture(noise_tex, vec2(up * 3.7 - look.y, 0.37 + jump * 1.7)).r - 0.5) * 0.7;
		float off = abs(across - wander * look.x * 0.5 * smoothstep(0.0, 0.15, up));
		float core = 1.0 - smoothstep(0.0, 0.045, off);
		float glow = exp(-off * 7.0) * 0.45;
		shape = (core * 2.2 + glow) * (0.7 + 0.3 * fx_chance(jump + look.y)) * border;
	} else {
		float narrow = mix(1.0, 0.3, age);
		float stream = texture(noise_tex, vec2(across * 0.35 + look.y, up * 0.6 - TIME * look.z * 0.6)).r;
		float fine = texture(noise_tex, vec2(across * 1.1 - look.y, up * 1.7 - TIME * look.z * 1.1)).r;
		float body = pow(max(0.0, 1.0 - abs(across) / narrow), 2.0) * (0.4 + 1.6 * stream * fine);
		float core = pow(max(0.0, 1.0 - abs(across) / (0.3 * narrow)), 2.0);
		shape = (body * 0.7 + core * 1.5) * smoothstep(0.0, 0.03, up);
	}

	shape *= fade * far_end;
	ALBEDO = tint.rgb;
	PREMUL_ALPHA_FACTOR = shape;
	ALPHA = clamp(tint.a * shape, 0.0, 1.0);
}
