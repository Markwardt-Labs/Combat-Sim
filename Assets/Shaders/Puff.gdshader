shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

#include "res://Assets/Shaders/Effects.gdshaderinc"

// A puff of a burst: mist, dust, smoke or spray. A soft card that faces whoever looks, torn at its rim by noise, eaten away as it ages and fading where it touches something solid, so that it never shows as a flat sheet cutting through the ground.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform float soft = 0.35;
varying vec4 shade;
varying float seed;
varying float age;
varying float deep;

void vertex() {
	vec3 center = MODEL_MATRIX[3].xyz;
	float width = length(MODEL_MATRIX[0].xyz);
	vec3 world = fx_facing(center, VERTEX.xy * width, INV_VIEW_MATRIX);
	vec4 seen = VIEW_MATRIX * vec4(world, 1.0);
	POSITION = PROJECTION_MATRIX * seen;
	deep = -seen.z;
	shade = COLOR;
	seed = INSTANCE_CUSTOM.x;
	age = INSTANCE_CUSTOM.y;
}

void fragment() {
	float reach = length(UV - 0.5) * 2.0;
	float grain = texture(noise_tex, UV * 0.55 + vec2(seed * 7.3, seed * 3.1 - age * 0.22)).r;
	float fine = texture(noise_tex, UV * 1.4 + vec2(-seed * 5.1, seed * 9.7 + age * 0.3)).r;
	float body = 1.0 - smoothstep(0.2, 1.0, reach + (grain - 0.5) * 1.1);
	float holes = smoothstep(age * 0.85 - 0.2, age * 0.85 + 0.3, grain * 0.65 + fine * 0.5);
	float gap = fx_reach(texture(depth_tex, SCREEN_UV).r, SCREEN_UV, INV_PROJECTION_MATRIX) - deep;
	float cover = body * holes * clamp(gap / soft, 0.0, 1.0) * (1.0 - smoothstep(0.85, 1.0, reach));
	ALBEDO = shade.rgb;
	PREMUL_ALPHA_FACTOR = cover;
	ALPHA = clamp(shade.a * cover, 0.0, 1.0);
}
