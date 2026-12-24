shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

// A blade of wind: a see-through crescent with a keen bright edge in front, streaks of air running back from it and points that thin out to nothing. The mesh gives the place across the blade in the first coordinate and from the edge backward in the second.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
instance uniform vec4 tint = vec4(1.0, 1.0, 1.0, 0.0);
instance uniform float age = 0.0;
// How much of the body shows behind the edge, a seed, how fast the streaks run and how bright the edge is.
instance uniform vec4 look = vec4(0.5, 0.0, 1.0, 1.0);

void fragment() {
	float across = UV.x;
	float back = UV.y;
	float tips = pow(max(0.0, sin(across * PI)), 0.6);
	float streaks = texture(noise_tex, vec2(across * 2.5 + look.y, back * 0.35 - TIME * look.z * 1.4)).r;
	float fine = texture(noise_tex, vec2(across * 7.0 - look.y, back * 0.8 - TIME * look.z * 2.6)).r;
	float edge = 1.0 - smoothstep(0.0, 0.1, back);
	float glow = 1.0 - smoothstep(0.0, 0.45, back);
	float body = (1.0 - smoothstep(0.1, 1.0, back + (streaks - 0.5) * 0.6)) * (0.35 + 1.8 * streaks * fine);
	float shape = (edge * 1.6 * look.w + glow * 0.3 + body * look.x) * tips * (1.0 - age) * (1.0 - smoothstep(0.85, 1.0, back));
	ALBEDO = tint.rgb;
	PREMUL_ALPHA_FACTOR = shape;
	ALPHA = clamp(tint.a * shape, 0.0, 1.0);
}
