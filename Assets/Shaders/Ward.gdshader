shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

#include "res://Assets/Shaders/Effects.gdshaderinc"

// The shell of a ward around a fighter: almost nothing where one looks straight through it, a bright rim where it turns away, slow veins of light that drift over it, and a glow where it meets the ground. A blow sends a ripple over it from the side that was struck.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
instance uniform vec4 tint = vec4(1.0, 0.85, 0.35, 0.0);
// How far the ripple of the last blow has run, from 0 to 1 where it is gone.
instance uniform float age = 1.0;
// How strongly the shell shows, a seed, the side the last blow came from as an angle about the upright axis, and nothing.
instance uniform vec4 look = vec4(1.0, 0.0, 0.0, 0.0);
varying float deep;
varying vec3 local;

void vertex() {
	local = VERTEX;
	deep = -(MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).z;
}

void fragment() {
	float facing = abs(dot(normalize(NORMAL), normalize(VIEW)));
	float rim = pow(max(1.0 - facing, 0.0), 3.5);
	vec2 flow = vec2(UV.x * 3.0 + TIME * 0.03 + look.y, UV.y * 2.0 - TIME * 0.07);
	float veins = texture(noise_tex, flow).r;
	float lines = pow(max(1.0 - abs(veins - 0.5) * 2.0, 0.0), 6.0);
	float cells = texture(noise_tex, flow * 2.0 + vec2(TIME * 0.05, 0.0)).r;
	vec3 struck = normalize(vec3(sin(look.z), 0.2, cos(look.z)));
	float away = acos(clamp(dot(normalize(local), struck), -1.0, 1.0)) / PI;
	float ripple = (1.0 - smoothstep(0.0, 0.12, abs(away - age * 1.2))) * (1.0 - age);
	float jolt = (1.0 - age) * (1.0 - age);
	float gap = fx_reach(texture(depth_tex, SCREEN_UV).r, SCREEN_UV, INV_PROJECTION_MATRIX) - deep;
	float touch = 1.0 - clamp(gap / 0.3, 0.0, 1.0);
	float shape = (rim * (0.3 + 0.7 * cells) + lines * rim * 0.5 + lines * 0.03 + touch * 0.4 + ripple * 0.9 + jolt * (rim * 1.2 + 0.1) + 0.008) * look.x;
	ALBEDO = tint.rgb;
	PREMUL_ALPHA_FACTOR = shape;
	ALPHA = clamp(tint.a * shape, 0.0, 1.0);
}
