shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

#include "res://Assets/Shaders/Effects.gdshaderinc"

// The mark a cut leaves in the air: a thin line of light that runs along the stroke, bends a little like the edge that made it, and thins out to nothing. It lies along the first axis of its node and turns about it toward whoever looks.
uniform float lift = 0.3;
instance uniform vec4 tint = vec4(1.0, 1.0, 1.0, 0.0);
instance uniform float age = 0.0;
// How much the line bends, how thick it starts, how much of a soft glow lies around it, and nothing.
instance uniform vec4 look = vec4(0.3, 0.12, 0.4, 0.0);

void vertex() {
	vec3 middle = MODEL_MATRIX[3].xyz;
	vec3 axis = MODEL_MATRIX[0].xyz;
	float width = length(MODEL_MATRIX[1].xyz);
	vec3 gap = CAMERA_POSITION_WORLD - middle;
	float away = max(length(gap), 0.001);
	middle += gap / away * min(lift, away * 0.5);
	vec3 world = fx_along(middle, axis, VERTEX.x, VERTEX.y, width, CAMERA_POSITION_WORLD);
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(world, 1.0);
}

void fragment() {
	float along = UV.x;
	float across = (UV.y - 0.5) * 2.0;
	float off = across - look.x * 0.6 * (0.5 - 4.0 * (along - 0.5) * (along - 0.5));
	float head = smoothstep(0.0, 0.3, age) * 1.15;
	float drawn = 1.0 - smoothstep(head - 0.15, head, along);
	float fade = 1.0 - smoothstep(0.2, 1.0, age);
	float taper = pow(max(0.0, sin(along * PI)), 0.7);
	float thick = max(look.y * taper * mix(1.0, 0.15, age), 0.0005);
	float core = (1.0 - smoothstep(0.0, thick, abs(off))) * step(0.001, taper);
	float glow = exp(-abs(off) * 5.0) * taper * smoothstep(0.0, 0.3, 1.0 - abs(across));
	float shape = (core * 1.5 + glow * look.z) * drawn * fade;
	ALBEDO = tint.rgb;
	PREMUL_ALPHA_FACTOR = shape;
	ALPHA = clamp(tint.a * shape, 0.0, 1.0);
}
