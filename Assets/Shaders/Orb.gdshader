shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

#include "res://Assets/Shaders/Effects.gdshaderinc"

// The heart of a missile of magic: a hot core in a corona that noise keeps tearing outward, like a small sun of fire, of arcane light or of spirit. The card faces whoever looks.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
instance uniform vec4 tint = vec4(1.0, 1.0, 1.0, 0.0);
instance uniform float age = 0.0;
// How wild the corona is, a seed, how large the core is and how fast the corona streams.
instance uniform vec4 look = vec4(0.5, 0.0, 0.35, 1.0);

void vertex() {
	vec3 anchor = MODEL_MATRIX[3].xyz;
	float width = length(MODEL_MATRIX[0].xyz);
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(fx_facing(anchor, VERTEX.xy * width, INV_VIEW_MATRIX), 1.0);
}

void fragment() {
	vec2 at = (UV - 0.5) * 2.0;
	float reach = length(at);
	float around = atan(at.y, at.x) / TAU;
	float flow = TIME * look.w;
	float coarse = texture(noise_tex, vec2(around * 2.0 + look.y, reach * 0.5 - flow * 0.6)).r;
	float fine = texture(noise_tex, vec2(around * 5.0 - look.y, reach * 1.1 - flow * 1.3)).r;
	float torn = reach + (coarse * 0.7 + fine * 0.4 - 0.55) * look.x;
	float corona = (1.0 - smoothstep(look.z * 0.6, 0.95, torn)) * (1.0 - smoothstep(0.7, 1.0, reach));
	float core = 1.0 - smoothstep(0.0, look.z, reach);
	float halo = pow(max(0.0, 1.0 - reach), 2.0);
	float shape = (corona * 0.8 + core * core * 2.2 + halo * 0.25) * (1.0 - age);
	float white = max(tint.r, max(tint.g, tint.b));
	ALBEDO = mix(tint.rgb, vec3(white), core * core * 0.85);
	PREMUL_ALPHA_FACTOR = shape;
	ALPHA = clamp(tint.a * shape, 0.0, 1.0);
}
