shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

// The body of a dragon of spirit: a long tube that writhes as it flies, glowing at its rim, with rows of scales and a ragged crest of flame along its back. The mesh lies straight along its third axis, head first, and gives the place around the body and along it in its first coordinates, and in its second ones whether a point belongs to the crest and how high on it.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
instance uniform vec4 tint = vec4(1.0, 0.6, 0.15, 0.0);
instance uniform float age = 0.0;
// How far the body swings, a seed, how fast the waves run down it and how many waves it holds.
instance uniform vec4 look = vec4(0.4, 0.0, 9.0, 7.0);
// Winds the body about the upright axis: how wide the coil is (none leaves it straight), how many turns the body makes, how far its head is above its tail and how fast it circles.
instance uniform vec4 coil = vec4(0.0);

void vertex() {
	float along = UV.y;
	float phase = along * look.w - TIME * look.z + look.y;
	float sway = (smoothstep(0.0, 0.3, along) * 0.9 + 0.1) * look.x;
	VERTEX.x += sin(phase) * sway;
	VERTEX.y += cos(phase * 0.8 + 1.3) * sway * 0.8;

	if (coil.x > 0.0) {
		float turn = along * coil.y * TAU - TIME * coil.w;
		vec3 outward = vec3(cos(turn), 0.0, sin(turn));
		VERTEX = outward * (coil.x + VERTEX.x) + vec3(0.0, coil.z * (1.0 - along) + VERTEX.y, 0.0);
		NORMAL = outward * NORMAL.x + vec3(0.0, NORMAL.y, 0.0);
	}
}

void fragment() {
	float around = UV.x;
	float along = UV.y;
	float tail = 1.0 - smoothstep(0.5, 1.0, along);
	float shape;

	if (UV2.x > 0.5) {
		float height = UV2.y;
		float flame = texture(noise_tex, vec2(along * 5.0 - TIME * 1.6 + look.y, height * 0.4 + TIME * 0.5)).r;
		shape = (1.0 - smoothstep(flame * 1.1 - 0.15, flame * 1.1 + 0.1, height)) * (1.0 - height) * 1.3;
	} else {
		float facing = abs(dot(normalize(NORMAL), normalize(VIEW)));
		float rim = pow(max(1.0 - facing, 0.0), 2.5);
		vec2 cell = vec2(around * 10.0, along * 44.0);
		cell.x += floor(cell.y) * 0.5;
		float far = length((fract(cell) - 0.5) * vec2(1.0, 1.3));
		float scales = smoothstep(0.5, 0.36, far) * smoothstep(0.16, 0.34, far);
		float spine = pow(max(sin(around * TAU), 0.0), 8.0);
		float flow = texture(noise_tex, vec2(around * 2.0, along * 3.0 - TIME * 1.5 + look.y)).r;
		float head = 1.0 - smoothstep(0.0, 0.12, along);
		shape = rim * 1.5 + scales * (0.08 + 0.3 * rim) + spine * 0.6 + flow * flow * 0.45 + head * 0.7 + 0.02;
	}

	shape *= tail * (1.0 - age);
	ALBEDO = tint.rgb;
	PREMUL_ALPHA_FACTOR = shape;
	ALPHA = clamp(tint.a * shape, 0.0, 1.0);
}
