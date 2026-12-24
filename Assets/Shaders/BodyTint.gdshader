shader_type spatial;
render_mode unshaded, blend_mix, cull_back, depth_draw_never, shadows_disabled;

// A glow laid over a whole body for a hit or a status: strongest at the outline, so the body under it stays readable.
uniform vec4 tint : source_color = vec4(0.0);
uniform float core = 0.15;
uniform float edge = 2.2;

void fragment() {
	// Thin cloth is one sheet seen from both sides, so its normal may point away from the eye: only its slant counts.
	float rim = pow(1.0 - abs(dot(normalize(NORMAL), normalize(VIEW))), edge);
	ALBEDO = tint.rgb;
	ALPHA = tint.a * mix(core, 1.0, rim);
}
