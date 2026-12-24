shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

// The skin of an orb of force: it shows only where it is seen edge on, and there only in strands of light that drift over it, so that it reads as a thin membrane around what burns inside it and never as a solid ball.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
instance uniform vec4 tint = vec4(1.0, 1.0, 1.0, 0.0);
instance uniform float age = 0.0;
// How keen the rim is, a seed, how fast the strands drift and how much light fills its face.
instance uniform vec4 look = vec4(2.5, 0.0, 0.5, 0.05);

void fragment() {
	float facing = abs(dot(normalize(NORMAL), normalize(VIEW)));
	float rim = pow(max(1.0 - facing, 0.0), look.x);
	float drift = TIME * look.z;
	float strands = texture(noise_tex, vec2(UV.x * 5.0 + look.y + drift, UV.y * 1.4 - drift * 0.6)).r;
	float fine = texture(noise_tex, vec2(UV.x * 11.0 - look.y - drift * 1.7, UV.y * 3.0 + drift)).r;
	float torn = smoothstep(0.38, 0.66, strands * 0.75 + fine * 0.4);
	float shape = (rim * (0.3 + torn * 1.4) + look.w * torn) * clamp(1.0 - age, 0.0, 1.0);
	ALBEDO = tint.rgb;
	PREMUL_ALPHA_FACTOR = shape;
	ALPHA = clamp(tint.a * shape, 0.0, 1.0);
}
