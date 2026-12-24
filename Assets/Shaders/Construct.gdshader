shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

// A thing made of light, like the hammer a judgement brings down: its faces are a thin shimmer, brighter where they turn away from the eye, and its edges are drawn keen and bright. The mesh gives each face the whole range of both coordinates.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
instance uniform vec4 tint = vec4(1.0, 0.9, 0.5, 0.0);
instance uniform float age = 0.0;
// How strongly the thing shows, a seed, how bright its edges are and how bright its faces.
instance uniform vec4 look = vec4(1.0, 0.0, 1.5, 0.2);

void fragment() {
	vec2 at = abs(UV - 0.5) * 2.0;
	float edge = smoothstep(0.84, 0.98, max(at.x, at.y));
	float facing = abs(dot(normalize(NORMAL), normalize(VIEW)));
	float shimmer = texture(noise_tex, UV * 0.8 + vec2(look.y, look.y - TIME * 0.4)).r;
	float face = (look.w + 0.3 * pow(max(1.0 - facing, 0.0), 2.0)) * (0.5 + shimmer);
	float shape = (edge * look.z + face) * look.x * (1.0 - age);
	ALBEDO = tint.rgb;
	PREMUL_ALPHA_FACTOR = shape;
	ALPHA = clamp(tint.a * shape, 0.0, 1.0);
}
