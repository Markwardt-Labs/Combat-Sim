shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

// A spark, a drop or a flake of a burst: a streak along its flight that turns its face to whoever looks, hot in the middle and soft at the rim. Its color is light that is added, and the alpha of that color is how much it covers what lies behind it, so the same card serves for a glowing spark and for a dark drop of blood.
uniform float core = 2.0;
uniform float thin = 0.0012;
varying vec4 shade;

void vertex() {
	vec3 center = MODEL_MATRIX[3].xyz;
	vec3 streak = MODEL_MATRIX[1].xyz;
	vec3 gap = CAMERA_POSITION_WORLD - center;
	float away = max(length(gap), 0.001);
	vec3 toward = gap / away;

	// Far away a spark would be thinner than a pixel and flicker in and out, so it keeps a least width on the screen.
	float width = length(MODEL_MATRIX[0].xyz);
	width = width > 0.0 ? max(width, away * thin) : 0.0;

	// Seen head on, a streak is as short as it looks from there, down to a dot.
	vec3 lying = streak - toward * dot(streak, toward);
	float reach = length(lying);
	vec3 up = reach > 0.0001 ? lying / reach : INV_VIEW_MATRIX[1].xyz;
	vec3 side = normalize(cross(up, toward));
	vec3 world = center + side * VERTEX.x * width + up * VERTEX.y * max(reach, width);
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(world, 1.0);
	shade = COLOR;
}

void fragment() {
	float glow = pow(max(0.0, 1.0 - length(UV - 0.5) * 2.0), core);
	ALBEDO = shade.rgb;
	PREMUL_ALPHA_FACTOR = glow;
	ALPHA = clamp(shade.a * glow, 0.0, 1.0);
}
