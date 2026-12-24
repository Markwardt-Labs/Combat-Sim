shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled;

// Where a raindrop lands: a ring that widens and fades over the short life of its particle.
varying float age;

void vertex() {
	age = INSTANCE_CUSTOM.y;
}

void fragment() {
	float reach = length(UV - 0.5) * 2.0;
	float ring = smoothstep(0.14, 0.0, abs(reach - age * 0.9)) * (1.0 - age);
	ALBEDO = vec3(0.55, 0.62, 0.68);
	ALPHA = ring * 0.3;
}
