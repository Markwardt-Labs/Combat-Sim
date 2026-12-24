shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

#include "res://Assets/Shaders/Effects.gdshaderinc"

// A burst of light at a point: a hot core in a soft halo, with thin rays through it when steel meets steel. The card faces whoever looks and stands a little in front of its place, so that the bodies around it do not cut it in half. At an age of zero it stays as it is, which makes it the glow around a thing as well.
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform float lift = 0.3;
uniform float soft = 0.5;
instance uniform vec4 tint = vec4(1.0, 1.0, 1.0, 0.0);
instance uniform float age = 0.0;
// How strong the rays are, how they are turned, how tight the core is and how much the whole grows while it fades.
instance uniform vec4 look = vec4(0.0, 0.0, 0.5, 0.3);
varying float deep;

void vertex() {
	vec3 anchor = MODEL_MATRIX[3].xyz;
	float width = length(MODEL_MATRIX[0].xyz);
	vec3 gap = CAMERA_POSITION_WORLD - anchor;
	float away = max(length(gap), 0.001);
	anchor += gap / away * min(lift, away * 0.5);
	float grown = 1.0 + look.w * (1.0 - pow(clamp(1.0 - age, 0.0, 1.0), 3.0));
	vec3 world = fx_facing(anchor, VERTEX.xy * width * grown, INV_VIEW_MATRIX);
	vec4 seen = VIEW_MATRIX * vec4(world, 1.0);
	POSITION = PROJECTION_MATRIX * seen;
	deep = -seen.z;
}

float ray(vec2 at, float turn) {
	vec2 along = vec2(cos(turn), sin(turn));
	float run = abs(dot(at, along));
	float off = abs(dot(at, vec2(-along.y, along.x)));
	return pow(max(0.0, 1.0 - run), 3.0) * exp(-off * 55.0);
}

void fragment() {
	vec2 at = (UV - 0.5) * 2.0;
	float reach = length(at);
	float fade = (1.0 - age) * (1.0 - age);
	float halo = pow(max(0.0, 1.0 - reach), 2.5);
	float core = pow(max(0.0, 1.0 - reach), mix(5.0, 16.0, look.z));
	float turn = look.y * TAU;
	float rays = ray(at, turn) + 0.7 * ray(at * 1.35, turn + 1.05) + 0.5 * ray(at * 1.8, turn + 2.2);
	float gap = fx_reach(texture(depth_tex, SCREEN_UV).r, SCREEN_UV, INV_PROJECTION_MATRIX) - deep;
	float shape = (halo * 0.35 + core * 1.6 + rays * look.x * (1.0 - age)) * fade * clamp(gap / soft, 0.0, 1.0);
	ALBEDO = tint.rgb;
	PREMUL_ALPHA_FACTOR = shape;
	ALPHA = clamp(tint.a * shape, 0.0, 1.0);
}
