shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

// A whirlwind: a funnel that sways as it stands, with bands of wind and spray turning about it, brightest where it is seen edge on and thinning out at its foot and its top. The mesh gives the place around the funnel in the first coordinate and the height in the second.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
instance uniform vec4 tint = vec4(0.35, 0.95, 0.85, 0.0);
instance uniform float age = 0.0;
// How far the bands twist as they climb, a seed, how fast they turn and how strongly the whole shows.
instance uniform vec4 look = vec4(1.5, 0.0, 1.0, 1.0);

void vertex() {
	float up = UV.y;
	float sway = up * up * 0.16;
	VERTEX.x += sin(TIME * 2.3 + up * 4.0 + look.y) * sway;
	VERTEX.z += cos(TIME * 1.9 + up * 3.4 + look.y) * sway;
}

void fragment() {
	float up = UV.y;
	float spin = UV.x * 2.0 - TIME * look.z * 0.9 + up * look.x;
	float bands = texture(noise_tex, vec2(spin, up * 0.7 - TIME * 0.35 + look.y)).r;
	float fine = texture(noise_tex, vec2(spin * 2.0 + 0.3, up * 2.1 - TIME * 0.8)).r;
	float streak = smoothstep(0.42, 0.72, bands * 0.7 + fine * 0.45);
	float facing = abs(dot(normalize(NORMAL), normalize(VIEW)));
	float rim = pow(max(1.0 - facing, 0.0), 1.5);
	float ends = smoothstep(0.0, 0.1, up) * (1.0 - smoothstep(0.55, 1.0, up));
	float shape = (streak * (0.3 + 0.7 * rim) + rim * 0.18) * ends * look.w * (1.0 - age);
	ALBEDO = tint.rgb;
	PREMUL_ALPHA_FACTOR = shape;
	ALPHA = clamp(tint.a * shape, 0.0, 1.0);
}
