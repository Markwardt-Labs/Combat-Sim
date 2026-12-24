shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

// What a swung weapon leaves in the air: a ribbon between where its edge was and where it is. A keen bright line where the tip passed, and behind it a soft body that is brushed along the swing, narrows toward the tip as it ages and is torn by noise, so that it shows as a crescent and never as a flat sheet. The mesh gives how old a point of the ribbon is in the first coordinate and how far out along the edge it lies in the second.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
instance uniform vec4 tint = vec4(1.0, 1.0, 1.0, 0.0);
// A seed, how wide the bright line of the tip is, how strong the body is, and nothing.
instance uniform vec4 look = vec4(0.0, 0.08, 0.45, 0.0);

void fragment() {
	float old = clamp(UV.x, 0.0, 1.0);
	float rise = clamp(UV.y, 0.0, 1.0);
	float fresh = 1.0 - old;
	float grain = texture(noise_tex, vec2(old * 1.3 + look.x, rise * 0.5 + look.x * 3.0)).r;
	float brushed = texture(noise_tex, vec2(old * 0.3 + look.x, rise * 3.5 - look.x)).r;
	float torn = smoothstep(old * 0.9 - 0.25, old * 0.9 + 0.2, grain * 0.6 + brushed * 0.55);
	float inner = mix(0.5, 0.96, pow(old, 0.6));
	float body = smoothstep(inner, 1.0, rise);
	body = body * body * pow(fresh, 1.5) * (0.35 + 1.2 * brushed) * torn;
	// The line dies away before the body does, or the end of a swing would hang in the air as a bare wire.
	float tip = (1.0 - smoothstep(0.0, look.y * (0.4 + 0.6 * fresh), 1.0 - rise)) * pow(fresh, 1.7) * smoothstep(0.1, 0.55, fresh);
	float lead = pow(fresh, 14.0) * smoothstep(0.1, 0.6, rise);
	float ends = smoothstep(0.0, 0.05, fresh) * (1.0 - smoothstep(0.985, 1.0, rise));
	float shape = (body * look.z + tip * 1.5 + lead * 0.35) * ends * COLOR.a;
	ALBEDO = tint.rgb;
	PREMUL_ALPHA_FACTOR = shape;
	ALPHA = clamp(tint.a * shape, 0.0, 1.0);
}
