shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

#include "res://Assets/Shaders/Effects.gdshaderinc"

// What a missile leaves behind it in the air: a streak from its head backward that narrows to a point, with noise streaming down it for fire and magic and nearly none for an arrow. It lies along the first axis of its node, the head at the node, and turns about that axis toward whoever looks, so it is as long at five frames a second as at a hundred.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
instance uniform vec4 tint = vec4(1.0, 1.0, 1.0, 0.0);
instance uniform float age = 0.0;
// How much noise tears it, a seed, how fast the noise streams and how thin the hot line in its middle is.
instance uniform vec4 look = vec4(0.5, 0.0, 1.0, 0.3);

void vertex() {
	vec3 head = MODEL_MATRIX[3].xyz;
	vec3 axis = MODEL_MATRIX[0].xyz;
	float width = length(MODEL_MATRIX[1].xyz);
	vec3 world = fx_along(head, axis, VERTEX.x, VERTEX.y, width, CAMERA_POSITION_WORLD);
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(world, 1.0);
}

void fragment() {
	float along = clamp(UV.x, 0.0, 1.0);
	float across = (UV.y - 0.5) * 2.0;
	float flow = TIME * look.z;
	float coarse = texture(noise_tex, vec2(along * 0.9 - flow * 0.9 + look.y, across * 0.25 + look.y)).r;
	float fine = texture(noise_tex, vec2(along * 2.3 - flow * 1.7 - look.y, across * 0.6 + 0.37)).r;
	float taper = pow(1.0 - along, 0.8);
	float torn = abs(across) + (coarse * 0.7 + fine * 0.5 - 0.6) * look.x * (0.4 + along);
	float body = (1.0 - smoothstep(taper * 0.25, max(taper, 0.001), torn)) * (1.0 - smoothstep(0.7, 1.0, abs(across)));
	float middle = 1.0 - smoothstep(0.0, look.w * taper + 0.001, abs(across));
	float fade = (1.0 - age) * pow(1.0 - along, 1.2) * smoothstep(0.0, 0.03, along);
	float shape = (body * 0.6 + middle * 1.4) * fade;
	ALBEDO = tint.rgb;
	PREMUL_ALPHA_FACTOR = shape;
	ALPHA = clamp(tint.a * shape, 0.0, 1.0);
}
